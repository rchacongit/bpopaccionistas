using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Retencion.Dominio;

/// <summary>
/// S-03: validación y catálogos. Convierte el JSON de <c>POST /calculos</c> en una solicitud tipada o lanza un
/// <see cref="RechazoException"/> con el código del contrato (RET-001 a RET-010; AL-01 a AL-05 de la HU-01).
/// Los esquemas no admiten campos adicionales: el nombre del accionista se rechaza con RET-010 (SD-08 de la HU-02).
/// Nunca completa un valor por defecto (AL-04) ni adivina un dato faltante (AL-03).
/// </summary>
public static partial class ValidadorSolicitud
{
    [GeneratedRegex(@"^[A-Za-z0-9-]{1,40}$")] private static partial Regex PatronIdCorrida();
    [GeneratedRegex(@"^[A-Za-z0-9-]{1,30}$")] private static partial Regex PatronIdDistribucion();
    [GeneratedRegex(@"^[0-9A-Za-z-]{1,20}$")] private static partial Regex PatronIdentificacion();
    [GeneratedRegex(@"^(0|[1-9][0-9]{0,17})(\.[0-9]{1,2})?$")] private static partial Regex PatronMonto();
    [GeneratedRegex(@"^(0|[1-9][0-9]{0,11})(\.[0-9]{1,4})?$")] private static partial Regex PatronPorAccion();
    [GeneratedRegex(@"^(100(\.0{1,2})?|[1-9]?[0-9](\.[0-9]{1,2})?)$")] private static partial Regex PatronTarifa();
    [GeneratedRegex(@"^[1-9][0-9]{0,11}$")] private static partial Regex PatronUvt();

    private static readonly string[] CamposRaiz = ["id_corrida", "distribucion", "accionista"];
    private static readonly string[] CamposDistribucion =
    [
        "id_distribucion", "ejercicio", "fecha_corte", "dividendo", "total_acciones", "numero_cuotas", "uvt",
        "umbral_uvt", "tarifas", "trasladable_total", "cuotas_trasladable_aval",
    ];
    private static readonly string[] CamposObligatoriosDistribucion =
    [
        "id_distribucion", "ejercicio", "fecha_corte", "dividendo", "total_acciones", "numero_cuotas", "uvt",
        "umbral_uvt", "tarifas", "trasladable_total",
    ];
    private static readonly string[] CamposTarifas =
        ["exento_por_norma", "grupo_empresarial", "concepto_7_5", "concepto_10", "mayor_300_uvt_10", "grupo_aval"];
    private static readonly string[] CamposAccionista =
        ["identificacion", "numero_acciones", "tipo_contribuyente", "concepto_retencion", "trasladable_ya_aplicada"];

    public static SolicitudCalculo Validar(JsonElement raiz, int anioActual)
    {
        if (raiz.ValueKind != JsonValueKind.Object)
            throw Rechazar("RET-003", "Solicitud no válida", "La solicitud debe ser un objeto JSON", "solicitud", "AL-04 de la HU-01");
        SinCamposAdicionales(raiz, CamposRaiz, "");

        string? idCorrida = null;
        if (raiz.TryGetProperty("id_corrida", out var ic))
        {
            if (ic.ValueKind != JsonValueKind.String || !PatronIdCorrida().IsMatch(ic.GetString()!))
                throw Invalido("id_corrida", "El identificador de la corrida no es válido");
            idCorrida = ic.GetString();
        }

        if (!raiz.TryGetProperty("distribucion", out var dist) || dist.ValueKind != JsonValueKind.Object)
            throw Falta("distribucion");
        var distribucion = LeerDistribucion(dist, anioActual);

        if (!raiz.TryGetProperty("accionista", out var acc) || acc.ValueKind != JsonValueKind.Object)
            throw Rechazar("RET-004", "Falta el accionista", "Falta el accionista", "accionista", "AL-02 de la HU-01");
        var accionista = LeerAccionista(acc);

        // Combinación de tipo y concepto (sección 7 de la HU-01).
        if (accionista.Tipo == TipoContribuyente.NaturalNoDomiciliada)
            throw Rechazar("RET-007", "Sin regla definida", "Sin regla definida: persona natural no domiciliada (SD-06 de la HU-01)",
                "accionista.tipo_contribuyente", "AL-03 y SD-06 de la HU-01");
        if (!Catalogos.CombinacionValida(accionista.Tipo, accionista.Concepto))
            throw Rechazar("RET-006", "Combinación no válida", "El tipo de contribuyente y el concepto no forman una combinación válida",
                "accionista.concepto_retencion", "AL-03 de la HU-01");

        // R30: Grupo Aval necesita las cuotas de su trasladable (AL-04 y AL-07).
        if (accionista.Concepto == ConceptoRetencion.GrupoAval)
        {
            if (distribucion.CuotasTrasladableAval is null)
                throw Rechazar("RET-009", "Faltan las cuotas de la trasladable de Grupo Aval",
                    "Seleccione las cuotas de la trasladable de Grupo Aval (12 o 6)", "distribucion.cuotas_trasladable_aval", "AL-04 y AL-07 de la HU-01");
            if (distribucion.CuotasTrasladableAval > distribucion.NumeroCuotas)
                throw Rechazar("RET-009", "Cuotas de la trasladable de Grupo Aval no válidas",
                    "Las cuotas de la trasladable de Grupo Aval no pueden superar el número de cuotas", "distribucion.cuotas_trasladable_aval", "AL-07 de la HU-01");
        }

        return new SolicitudCalculo(idCorrida, distribucion, accionista);
    }

    private static ParametrosDistribucion LeerDistribucion(JsonElement d, int anioActual)
    {
        SinCamposAdicionales(d, CamposDistribucion, "distribucion.");
        foreach (var campo in CamposObligatoriosDistribucion)
            if (!d.TryGetProperty(campo, out var v) || v.ValueKind == JsonValueKind.Null) throw Falta($"distribucion.{campo}");

        var id = Texto(d, "id_distribucion");
        if (id is null || !PatronIdDistribucion().IsMatch(id)) throw Invalido("distribucion.id_distribucion", "El identificador de la distribución no es válido");

        int ejercicio = Entero(d, "ejercicio", 1900, 9999);
        if (ejercicio > anioActual) throw Invalido("distribucion.ejercicio", "El ejercicio no puede ser mayor al año actual");

        var fechaTexto = Texto(d, "fecha_corte");
        if (!DateOnly.TryParseExact(fechaTexto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            throw Invalido("distribucion.fecha_corte", "La fecha de corte no es válida (aaaa-mm-dd)");

        var dividendo = LeerDividendo(d.GetProperty("dividendo"));

        var totalEl = d.GetProperty("total_acciones");
        if (totalEl.ValueKind != JsonValueKind.Number || !totalEl.TryGetInt64(out long total))
            throw Invalido("distribucion.total_acciones", "El total de acciones debe ser un entero");
        if (total <= 0) throw Rechazar("RET-001", "Total de acciones no válido", "El total de acciones debe ser mayor que cero", "distribucion.total_acciones", "AL-01 de la HU-01");

        int cuotas = Entero(d, "numero_cuotas", 1, 12);
        var uvtTexto = Texto(d, "uvt");
        if (uvtTexto is null || !PatronUvt().IsMatch(uvtTexto)) throw Invalido("distribucion.uvt", "La UVT debe ser un entero mayor que cero, en pesos");
        int umbral = Entero(d, "umbral_uvt", 1, int.MaxValue);

        var tarifasEl = d.GetProperty("tarifas");
        if (tarifasEl.ValueKind != JsonValueKind.Object) throw Invalido("distribucion.tarifas", "Las tarifas deben ser un objeto");
        SinCamposAdicionales(tarifasEl, CamposTarifas, "distribucion.tarifas.");
        decimal Tarifa(string campo)
        {
            if (!tarifasEl.TryGetProperty(campo, out _)) throw Falta($"distribucion.tarifas.{campo}");
            var t = Texto(tarifasEl, campo);
            if (t is null || !PatronTarifa().IsMatch(t)) throw Invalido($"distribucion.tarifas.{campo}", "La tarifa debe estar entre 0 y 100, con hasta 2 decimales");
            return decimal.Parse(t, CultureInfo.InvariantCulture);
        }
        var tarifas = new TarifasPorConcepto(Tarifa("exento_por_norma"), Tarifa("grupo_empresarial"), Tarifa("concepto_7_5"),
            Tarifa("concepto_10"), Tarifa("mayor_300_uvt_10"), Tarifa("grupo_aval"));

        var trasTexto = Texto(d, "trasladable_total");
        if (trasTexto is null || !PatronMonto().IsMatch(trasTexto))
            throw Invalido("distribucion.trasladable_total", "La retención trasladable total debe ser un valor mayor o igual a cero, con hasta 2 decimales");

        int? aval = null;
        if (d.TryGetProperty("cuotas_trasladable_aval", out var avalEl) && avalEl.ValueKind != JsonValueKind.Null)
        {
            if (avalEl.ValueKind != JsonValueKind.Number || !avalEl.TryGetInt32(out int a) || (a != 6 && a != 12))
                throw Invalido("distribucion.cuotas_trasladable_aval", "Las cuotas de la trasladable de Grupo Aval deben ser 12 o 6");
            aval = a;
        }

        return new ParametrosDistribucion(id, ejercicio, fecha, dividendo, total, cuotas, long.Parse(uvtTexto, CultureInfo.InvariantCulture),
            umbral, tarifas, decimal.Parse(trasTexto, CultureInfo.InvariantCulture), aval);
    }

    private static Dividendo LeerDividendo(JsonElement el)
    {
        if (el.ValueKind != JsonValueKind.Object) throw Invalido("distribucion.dividendo", "El dividendo debe ser un objeto");
        SinCamposAdicionales(el, ["forma", "valor"], "distribucion.dividendo.");
        var forma = Texto(el, "forma");
        if (!el.TryGetProperty("valor", out var valorEl)) throw Falta("distribucion.dividendo.valor");
        var valorTexto = valorEl.ValueKind == JsonValueKind.String ? valorEl.GetString() : null;
        if (valorTexto is null) throw Invalido("distribucion.dividendo.valor", "El valor del dividendo debe ser un texto decimal");
        FormaDividendo f;
        System.Text.RegularExpressions.Regex patron;
        switch (forma)
        {
            case "DIVIDENDOS_ANIO": f = FormaDividendo.DividendosAnio; patron = PatronMonto(); break;
            case "DIVIDENDO_ACCION_MENSUAL": f = FormaDividendo.DividendoAccionMensual; patron = PatronPorAccion(); break;
            default: throw Invalido("distribucion.dividendo.forma", "La forma del dividendo no es válida");
        }
        if (!patron.IsMatch(valorTexto)) throw Invalido("distribucion.dividendo.valor", "El valor del dividendo no es válido");
        var valor = decimal.Parse(valorTexto, CultureInfo.InvariantCulture);
        if (valor <= 0m) throw Rechazar("RET-001", "Dividendo no válido", "El dividendo de la distribución debe ser mayor que cero", "distribucion.dividendo.valor", "AL-01 de la HU-01");
        return new Dividendo(f, valor);
    }

    private static Accionista LeerAccionista(JsonElement a)
    {
        SinCamposAdicionales(a, CamposAccionista, "accionista.");

        var id = a.TryGetProperty("identificacion", out var idEl) && idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(id) || !PatronIdentificacion().IsMatch(id))
            throw Rechazar("RET-004", "Identificación no válida", "Falta la identificación del accionista o no es válida", "accionista.identificacion", "AL-02 de la HU-01");

        if (!a.TryGetProperty("numero_acciones", out var accEl) || accEl.ValueKind != JsonValueKind.Number || !accEl.TryGetInt64(out long acciones) || acciones <= 0)
            throw Rechazar("RET-004", "Número de acciones no válido", "El número de acciones debe ser un entero mayor que cero", "accionista.numero_acciones", "AL-02 de la HU-01");

        var concepto = a.TryGetProperty("concepto_retencion", out var cEl) && cEl.ValueKind == JsonValueKind.String ? cEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(concepto))
            throw Rechazar("RET-005", "Concepto vacío", "Contabilidad debe completarlo con RUT o carta", "accionista.concepto_retencion", "AL-03 de la HU-01");
        if (!Catalogos.TryConcepto(concepto, out var conceptoValor))
            throw Rechazar("RET-006", "Concepto no válido", "Concepto no válido; use un valor de la lista", "accionista.concepto_retencion", "AL-03 de la HU-01");

        var tipo = a.TryGetProperty("tipo_contribuyente", out var tEl) && tEl.ValueKind == JsonValueKind.String ? tEl.GetString() : null;
        if (!Catalogos.TryTipo(tipo, out var tipoValor))
            throw Rechazar("RET-006", "Tipo no válido", "Tipo de contribuyente no válido; use un valor de la lista", "accionista.tipo_contribuyente", "AL-03 de la HU-01");

        if (!a.TryGetProperty("trasladable_ya_aplicada", out var mEl) || mEl.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw Rechazar("RET-008", "Falta la marca de trasladable", "Indique si la trasladable ya se aplicó (Sí o No)", "accionista.trasladable_ya_aplicada", "AL-05 de la HU-01");

        return new Accionista(id, acciones, tipoValor, conceptoValor, mEl.GetBoolean());
    }

    // ---- Utilidades ----

    private static string? Texto(JsonElement o, string campo) =>
        o.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int Entero(JsonElement o, string campo, int minimo, int maximo)
    {
        var v = o.GetProperty(campo);
        if (v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int n) || n < minimo || n > maximo)
            throw Invalido($"distribucion.{campo}", campo == "numero_cuotas" ? "El número de cuotas debe estar entre 1 y 12" : $"El valor de {campo} no es válido");
        return n;
    }

    private static void SinCamposAdicionales(JsonElement o, string[] permitidos, string prefijo)
    {
        foreach (var p in o.EnumerateObject())
            if (Array.IndexOf(permitidos, p.Name) < 0)
                throw Rechazar("RET-010", "Campo no admitido", $"La solicitud trae un campo no admitido: {prefijo}{p.Name}", prefijo + p.Name, "SD-08 de la HU-02");
    }

    private static RechazoException Falta(string campo) =>
        Rechazar("RET-002", "Falta un parámetro", $"Falta un parámetro de la distribución: {campo}", campo, "AL-04 de la HU-01");

    private static RechazoException Invalido(string campo, string motivo) =>
        Rechazar("RET-003", "Parámetro no válido", motivo, campo, "AL-04 de la HU-01");

    private static RechazoException Rechazar(string codigo, string titulo, string motivo, string campo, string regla) =>
        new(new Rechazo(codigo, titulo, motivo, 422, campo, regla));
}

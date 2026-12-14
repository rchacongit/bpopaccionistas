using System.Globalization;
using System.Text.Json;
using Retencion.Archivos;
using Retencion.Dominio;

namespace Retencion.Api;

/// <summary>
/// Lee los cuerpos JSON de los endpoints de archivos. Los esquemas del contrato no admiten campos adicionales:
/// por eso un nombre o un monto en los rechazos se rechaza (RET-010) y nunca llega al archivo (SG-06).
/// </summary>
public static class CuerposArchivos
{
    public static IReadOnlyList<RechazoFila> ErroresCarga(JsonElement raiz)
    {
        Objeto(raiz, "solicitud", ["filas_rechazadas"]);
        var lista = Lista(raiz, "filas_rechazadas", minimo: 1);
        var salida = new List<RechazoFila>();
        foreach (var e in lista)
        {
            Objeto(e, "filas_rechazadas", ["fila", "identificacion", "columna", "codigo", "motivo"]);
            salida.Add(new RechazoFila(Entero(e, "fila"), TextoOpcional(e, "identificacion"), Texto(e, "columna"), Texto(e, "codigo"), Texto(e, "motivo")));
        }
        return salida;
    }

    public static (string IdCorrida, IReadOnlyList<RechazoCorrida> Rechazos) Rechazos(JsonElement raiz)
    {
        Objeto(raiz, "solicitud", ["id_corrida", "datos_sinteticos", "rechazos"]);
        var id = Texto(raiz, "id_corrida");
        var salida = new List<RechazoCorrida>();
        foreach (var e in Lista(raiz, "rechazos", minimo: 1))
        {
            Objeto(e, "rechazos", ["fila", "identificacion", "origen", "columna", "codigo", "motivo"]);
            var origen = Texto(e, "origen");
            if (origen is not ("FORMULARIO" or "SERVICIO" or "TECNICO")) throw Invalido("rechazos.origen", "El origen del rechazo no es válido");
            salida.Add(new RechazoCorrida(Entero(e, "fila"), TextoOpcional(e, "identificacion"), origen, TextoOpcional(e, "columna"), Texto(e, "codigo"), Texto(e, "motivo")));
        }
        return (id, salida);
    }

    public static CorridaExportada Corrida(JsonElement raiz)
    {
        Objeto(raiz, "solicitud", ["id_corrida", "fecha_hora_corrida", "datos_sinteticos", "parametros", "filas", "resumen", "cobertura"]);
        var fecha = DateTimeOffset.TryParse(Texto(raiz, "fecha_hora_corrida"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)
            ? f : throw Invalido("fecha_hora_corrida", "La fecha y hora de la corrida no son válidas");
        bool sinteticos = raiz.TryGetProperty("datos_sinteticos", out var ds) && ds.ValueKind == JsonValueKind.True;

        var filas = new List<FilaCorridaExportada>();
        foreach (var e in Lista(raiz, "filas", minimo: 1))
        {
            Objeto(e, "filas", ["fila", "identificacion", "nombre", "numero_acciones", "tipo_contribuyente", "concepto_retencion", "estado", "columna", "codigo", "motivo", "resultado"]);
            var estado = Texto(e, "estado");
            if (estado is not ("CALCULADO" or "RECHAZADO_FORMULARIO" or "RECHAZADO_SERVICIO" or "ERROR_TECNICO" or "PENDIENTE"))
                throw Invalido("filas.estado", "El estado de la fila no es válido");
            ResultadoExportado? resultado = e.TryGetProperty("resultado", out var r) && r.ValueKind == JsonValueKind.Object ? LeerResultado(r) : null;
            filas.Add(new FilaCorridaExportada(Entero(e, "fila"), TextoOpcional(e, "identificacion"), TextoOpcional(e, "nombre"),
                e.TryGetProperty("numero_acciones", out var na) && na.ValueKind == JsonValueKind.Number ? na.GetInt64() : null,
                TextoOpcional(e, "tipo_contribuyente"), TextoOpcional(e, "concepto_retencion"), estado,
                TextoOpcional(e, "columna"), TextoOpcional(e, "codigo"), TextoOpcional(e, "motivo"), resultado));
        }

        var res = Propiedad(raiz, "resumen");
        var fpe = Propiedad(res, "filas_por_estado");
        var tot = Propiedad(res, "totales");
        var cob = Propiedad(raiz, "cobertura");
        var par = Propiedad(raiz, "parametros");
        var div = Propiedad(par, "dividendo");
        var tarifas = Propiedad(par, "tarifas").EnumerateObject().Select(p => new KeyValuePair<string, string>(p.Name, p.Value.GetString() ?? "")).ToList();

        return new CorridaExportada(
            Texto(raiz, "id_corrida"), fecha, sinteticos,
            new ParametrosExportados(Texto(par, "id_distribucion"), Entero(par, "ejercicio"), Texto(par, "fecha_corte"), Texto(div, "forma"), Texto(div, "valor"),
                par.GetProperty("total_acciones").GetInt64(), Entero(par, "numero_cuotas"), Texto(par, "uvt"), Entero(par, "umbral_uvt"), tarifas, Texto(par, "trasladable_total")),
            filas,
            new FilasPorEstado(Entero(fpe, "total"), Entero(fpe, "calculadas"), Entero(fpe, "rechazadas_formulario"), Entero(fpe, "rechazadas_servicio"), Entero(fpe, "error_tecnico"), Entero(fpe, "pendientes")),
            new TotalesCorrida(Monto(tot, "dividendos"), Monto(tot, "retencion"), Monto(tot, "trasladable"), Monto(tot, "neto")),
            new CoberturaCorrida(Propiedad(cob, "acciones_corrida").GetInt64(), Monto(cob, "participacion_corrida_porcentaje"),
                Comparacion(Propiedad(cob, "dividendos")), Comparacion(Propiedad(cob, "trasladable"))));
    }

    private static ComparacionCobertura Comparacion(JsonElement e) => new(Monto(e, "corrida"), Monto(e, "distribucion"), Monto(e, "diferencia"));

    private static ResultadoExportado LeerResultado(JsonElement r)
    {
        var anual = Propiedad(r, "anual");
        var cuotas = Lista(r, "cuotas", minimo: 1).Select(c => new CuotaExportada(Entero(c, "numero"), Monto(c, "dividendos"), Monto(c, "retencion"), Monto(c, "trasladable"), Monto(c, "neto"))).ToList();
        var reglas = r.TryGetProperty("reglas_aplicadas", out var rl) && rl.ValueKind == JsonValueKind.Array
            ? rl.EnumerateArray().Select(g => new ReglaExportada(Texto(g, "regla"), Texto(g, "estado"), TextoOpcional(g, "supuesto"))).ToList()
            : [];
        return new ResultadoExportado(Monto(r, "participacion_porcentaje"), Monto(anual, "dividendos"), Monto(anual, "retencion"), Monto(anual, "trasladable"), Monto(anual, "neto"),
            r.TryGetProperty("trasladable_aplicada_en_esta_respuesta", out var t) && t.ValueKind == JsonValueKind.True, cuotas, reglas);
    }

    // ---- Utilidades ----
    private static void Objeto(JsonElement e, string campo, string[] permitidos)
    {
        if (e.ValueKind != JsonValueKind.Object) throw Invalido(campo, "El valor debe ser un objeto");
        foreach (var p in e.EnumerateObject())
            if (Array.IndexOf(permitidos, p.Name) < 0)
                throw new RechazoException(new Rechazo("RET-010", "Campo no admitido", $"La solicitud trae un campo no admitido: {p.Name}", 422, p.Name, "SD-08 de la HU-02"));
    }

    private static JsonElement Propiedad(JsonElement e, string nombre) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nombre, out var v) ? v : throw Invalido(nombre, $"Falta {nombre}");

    private static IEnumerable<JsonElement> Lista(JsonElement e, string nombre, int minimo)
    {
        var l = Propiedad(e, nombre);
        if (l.ValueKind != JsonValueKind.Array || l.GetArrayLength() < minimo) throw Invalido(nombre, $"{nombre} debe traer al menos {minimo} elemento(s)");
        return l.EnumerateArray();
    }

    private static string Texto(JsonElement e, string nombre) =>
        Propiedad(e, nombre) is { ValueKind: JsonValueKind.String } v ? v.GetString()! : throw Invalido(nombre, $"{nombre} debe ser texto");

    private static string? TextoOpcional(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int Entero(JsonElement e, string nombre) =>
        Propiedad(e, nombre) is { ValueKind: JsonValueKind.Number } v && v.TryGetInt32(out int n) ? n : throw Invalido(nombre, $"{nombre} debe ser un entero");

    private static decimal Monto(JsonElement e, string nombre) =>
        decimal.TryParse(Texto(e, nombre), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : throw Invalido(nombre, $"{nombre} debe ser un monto decimal en texto");

    private static RechazoException Invalido(string campo, string motivo) =>
        new(new Rechazo("RET-003", "Solicitud no válida", motivo, 422, campo, "Contrato OpenAPI 0.2.0"));
}

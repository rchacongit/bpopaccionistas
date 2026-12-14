using Retencion.Archivos;
using Retencion.Dominio;

namespace Retencion.Api;

/// <summary>Convierte los modelos a los objetos JSON del contrato 0.2.0 (montos como texto decimal, ADR-04).</summary>
public static class Serializacion
{
    public static Dictionary<string, object?> Parametros(ParametrosDistribucion p)
    {
        var d = new Dictionary<string, object?>
        {
            ["id_distribucion"] = p.IdDistribucion,
            ["ejercicio"] = p.Ejercicio,
            ["fecha_corte"] = p.FechaCorte.ToString("yyyy-MM-dd"),
            ["dividendo"] = new Dictionary<string, object?>
            {
                ["forma"] = p.Dividendo.Forma == FormaDividendo.DividendosAnio ? "DIVIDENDOS_ANIO" : "DIVIDENDO_ACCION_MENSUAL",
                ["valor"] = p.Dividendo.Forma == FormaDividendo.DividendosAnio
                    ? p.Dividendo.Valor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    : p.Dividendo.Valor.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture),
            },
            ["total_acciones"] = p.TotalAcciones,
            ["numero_cuotas"] = p.NumeroCuotas,
            ["uvt"] = p.Uvt.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["umbral_uvt"] = p.UmbralUvt,
            ["tarifas"] = new Dictionary<string, object?>
            {
                ["exento_por_norma"] = Catalogos.Porcentaje(p.Tarifas.ExentoPorNorma),
                ["grupo_empresarial"] = Catalogos.Porcentaje(p.Tarifas.GrupoEmpresarial),
                ["concepto_7_5"] = Catalogos.Porcentaje(p.Tarifas.Concepto7_5),
                ["concepto_10"] = Catalogos.Porcentaje(p.Tarifas.Concepto10),
                ["mayor_300_uvt_10"] = Catalogos.Porcentaje(p.Tarifas.Mayor300Uvt10),
                ["grupo_aval"] = Catalogos.Porcentaje(p.Tarifas.GrupoAval),
            },
            ["trasladable_total"] = Catalogos.Monto(p.TrasladableTotal),
        };
        if (p.CuotasTrasladableAval is not null) d["cuotas_trasladable_aval"] = p.CuotasTrasladableAval;
        return d;
    }

    public static Dictionary<string, object?> Resultado(Guid idSolicitud, DateTimeOffset fechaHora, SolicitudCalculo s, ResultadoLiquidacion r)
    {
        var desglose = new Dictionary<string, object?>
        {
            ["base_retencion"] = Catalogos.Monto(r.Desglose.BaseRetencion),
            ["tarifa_aplicada_porcentaje"] = Catalogos.Porcentaje(r.Desglose.TarifaAplicadaPorcentaje),
        };
        if (r.Desglose.UmbralPesos is { } u) desglose["umbral_pesos"] = Catalogos.Monto(u);
        if (r.Desglose.ExcesoUmbral is { } e) desglose["exceso_umbral"] = Catalogos.Monto(e);

        var resultado = new Dictionary<string, object?>
        {
            ["id_solicitud"] = idSolicitud.ToString(),
        };
        if (s.IdCorrida is not null) resultado["id_corrida"] = s.IdCorrida;
        resultado["fecha_hora"] = fechaHora.ToString("yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture);
        resultado["estado"] = "CALCULADO";
        resultado["datos_sinteticos"] = true; // CA-18 de la HU-01
        resultado["version_calculo"] = Catalogos.VersionCalculo;
        resultado["identificacion"] = s.Accionista.Identificacion;
        resultado["participacion_porcentaje"] = Catalogos.Porcentaje(r.ParticipacionPorcentaje);
        resultado["anual"] = Valores(r.Anual);
        resultado["desglose"] = desglose;
        resultado["cuotas"] = r.Cuotas.Select(c => new Dictionary<string, object?>
        {
            ["numero"] = c.Numero,
            ["dividendos"] = Catalogos.Monto(c.Dividendos),
            ["retencion"] = Catalogos.Monto(c.Retencion),
            ["trasladable"] = Catalogos.Monto(c.Trasladable),
            ["neto"] = Catalogos.Monto(c.Neto),
        }).ToList();
        resultado["trasladable_aplicada_en_esta_respuesta"] = r.TrasladableAplicadaEnEstaRespuesta;
        resultado["parametros_usados"] = Parametros(s.Distribucion);
        resultado["reglas_aplicadas"] = Reglas(r.ReglasAplicadas);
        return resultado;
    }

    public static List<Dictionary<string, object?>> Reglas(IReadOnlyList<ReglaAplicada> reglas) => reglas.Select(g =>
    {
        var d = new Dictionary<string, object?>
        {
            ["regla"] = g.Regla,
            ["descripcion"] = g.Descripcion,
            ["estado"] = g.Estado.ToString().ToUpperInvariant(),
        };
        if (g.Supuesto is not null) d["supuesto"] = g.Supuesto;
        return d;
    }).ToList();

    private static Dictionary<string, object?> Valores(ValoresPeriodo v) => new()
    {
        ["dividendos"] = Catalogos.Monto(v.Dividendos),
        ["retencion"] = Catalogos.Monto(v.Retencion),
        ["trasladable"] = Catalogos.Monto(v.Trasladable),
        ["neto"] = Catalogos.Monto(v.Neto),
    };

    public static Dictionary<string, object?> Problema(Rechazo r, Guid? idSolicitud = null)
    {
        var d = new Dictionary<string, object?>
        {
            ["type"] = $"urn:retencion-fuente:problema:{r.Codigo}",
            ["title"] = r.Titulo,
            ["status"] = r.Estado,
            ["codigo"] = r.Codigo,
            ["motivo"] = r.Motivo,
        };
        if (r.Campo is not null) d["campo"] = r.Campo;
        if (r.Regla is not null) d["regla"] = r.Regla;
        if (idSolicitud is not null) d["id_solicitud"] = idSolicitud.Value.ToString();
        return d;
    }

    public static Dictionary<string, object?> Lectura(LecturaArchivo l) => new()
    {
        ["version_plantilla"] = l.VersionPlantilla,
        ["incluye_nombre"] = l.IncluyeNombre,
        ["total_filas"] = l.TotalFilas,
        ["requiere_cuotas_aval"] = l.RequiereCuotasAval,
        ["filas_validas"] = l.FilasValidas.Select(f =>
        {
            var d = new Dictionary<string, object?> { ["fila"] = f.Fila, ["identificacion"] = f.Identificacion };
            if (f.Nombre is not null) d["nombre"] = f.Nombre;
            d["numero_acciones"] = f.NumeroAcciones;
            d["tipo_contribuyente"] = f.TipoContribuyente;
            d["concepto_retencion"] = f.ConceptoRetencion;
            d["trasladable_ya_aplicada"] = f.TrasladableYaAplicada;
            return d;
        }).ToList(),
        ["filas_rechazadas"] = l.FilasRechazadas.Select(r =>
        {
            var d = new Dictionary<string, object?> { ["fila"] = r.Fila };
            if (r.Identificacion is not null) d["identificacion"] = r.Identificacion;
            d["columna"] = r.Columna; d["codigo"] = r.Codigo; d["motivo"] = r.Motivo;
            return d;
        }).ToList(),
    };
}

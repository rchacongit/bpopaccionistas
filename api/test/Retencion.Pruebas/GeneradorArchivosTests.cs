using ClosedXML.Excel;
using Retencion.Archivos;
using Retencion.Dominio;
using Xunit;

namespace Retencion.Pruebas;

public class GeneradorArchivosTests
{
    private static readonly GeneradorArchivos Generador = new();

    private static ResultadoExportado Resultado(long acciones, TipoContribuyente t, ConceptoRetencion c)
    {
        var r = MotorLiquidacion.Liquidar(Datos.Parametros(), Datos.Accionista("X", acciones, t, c));
        return new ResultadoExportado(r.ParticipacionPorcentaje, r.Anual.Dividendos, r.Anual.Retencion, r.Anual.Trasladable, r.Anual.Neto,
            r.TrasladableAplicadaEnEstaRespuesta,
            r.Cuotas.Select(q => new CuotaExportada(q.Numero, q.Dividendos, q.Retencion, q.Trasladable, q.Neto)).ToList(),
            r.ReglasAplicadas.Select(g => new ReglaExportada(g.Regla, g.Estado.ToString().ToUpperInvariant(), g.Supuesto)).ToList());
    }

    /// <summary>Corrida de prueba de la HU-03 (sección 11): 6 calculadas, 1 rechazada por el formulario y 1 por el servicio.</summary>
    private static CorridaExportada CorridaPrueba(bool conNombre = false)
    {
        var casos = new (int Fila, string Id, long Acc, TipoContribuyente T, ConceptoRetencion C, string Tipo, string Concepto)[]
        {
            (2, "ID-0001", 15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5, "JURIDICA_DOMICILIADA", "CONCEPTO_7_5"),
            (3, "ID-0002", 24_000_000, TipoContribuyente.JuridicaNoDomiciliada, ConceptoRetencion.Concepto10, "JURIDICA_NO_DOMICILIADA", "CONCEPTO_10"),
            (4, "ID-0003", 90_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.ExentoPorNorma, "JURIDICA_DOMICILIADA", "EXENTO_POR_NORMA"),
            (5, "ID-0004", 36_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.GrupoEmpresarial, "JURIDICA_DOMICILIADA", "GRUPO_EMPRESARIAL"),
            (6, "ID-0005", 2_500_000, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10, "NATURAL_DOMICILIADA", "MAYOR_300_UVT_10"),
            (7, "ID-0006", 999_900, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10, "NATURAL_DOMICILIADA", "MAYOR_300_UVT_10"),
        };
        var filas = new List<FilaCorridaExportada>();
        foreach (var c in casos)
            filas.Add(new FilaCorridaExportada(c.Fila, c.Id, conNombre ? $"Nombre Sintetico {c.Id}" : null, c.Acc, c.Tipo, c.Concepto, "CALCULADO", null, null, null, Resultado(c.Acc, c.T, c.C)));
        filas.Add(new FilaCorridaExportada(8, "ID-0007", null, 10_000_000, "JURIDICA_DOMICILIADA", null, "RECHAZADO_FORMULARIO", "concepto_retencion", "FIL-006", "Contabilidad debe completarlo con RUT o carta", null));
        filas.Add(new FilaCorridaExportada(9, "ID-0008", null, 5_000_000, "NATURAL_NO_DOMICILIADA", "CONCEPTO_10", "RECHAZADO_SERVICIO", null, "RET-007", "Sin regla definida: persona natural no domiciliada (SD-06 de la HU-01)", null));
        var parametros = new ParametrosExportados("DIV-2026-DEMO", 2026, "2026-12-01", "DIVIDENDOS_ANIO", "96000000000.00", 8_000_000_000, 12, "40000", 300,
            [new("exento_por_norma", "0"), new("concepto_7_5", "7.5")], "400000000.00");
        return new CorridaExportada("CORRIDA-20261211-001", DateTimeOffset.Parse("2026-12-11T10:00:00-05:00"), true, parametros, filas,
            new FilasPorEstado(8, 6, 1, 1, 0, 0), new TotalesCorrida(2_021_998_800m, 44_100_000m, 8_424_995m, 1_969_473_805m),
            new CoberturaCorrida(168_499_900, 2.10624875m, new(2_021_998_800m, 96_000_000_000m, -93_978_001_200m), new(8_424_995m, 400_000_000m, -391_575_005m)));
    }

    private static XLWorkbook Abrir(byte[] bytes) => new(new MemoryStream(bytes));

    [Fact] // CA-01 de la HU-02: la plantilla trae las seis columnas, la hoja Control y se lee de vuelta
    public void Plantilla_con_columnas_listas_y_control()
    {
        using var libro = Abrir(Generador.Plantilla(200));
        var h = libro.Worksheet("Accionistas");
        Assert.Equal(LectorPlantilla.Columnas, Enumerable.Range(1, 6).Select(c => h.Cell(1, c).GetString()).ToArray());
        Assert.Equal("version_plantilla", libro.Worksheet("Control").Cell(1, 1).GetString());
        Assert.Equal("1", libro.Worksheet("Control").Cell(1, 2).GetString());
        Assert.Equal("7,5%", libro.Worksheet("Listas").Cell(3, 2).GetString());
        // El lector rechaza la plantilla vacía por falta de accionistas, no por estructura (ARC-006).
        var e = Assert.Throws<RechazoException>(() => ArchivosHelper.Leer(Generador.Plantilla(200)));
        Assert.Equal("ARC-006", e.Rechazo.Codigo);
    }

    [Fact] // CA-17 de la HU-02
    public void Errores_de_carga_sin_montos_ni_nombres()
    {
        var bytes = Generador.ErroresCarga([new RechazoFila(8, "ID-0007", "concepto_retencion", "FIL-006", "Contabilidad debe completarlo con RUT o carta")]);
        using var libro = Abrir(bytes);
        var h = libro.Worksheet("Errores");
        Assert.Equal(new[] { "Fila", "Identificación", "Columna", "Código", "Motivo" }, Enumerable.Range(1, 5).Select(c => h.Cell(1, c).GetString()).ToArray());
        Assert.Equal(new[] { "8", "ID-0007", "concepto_retencion", "FIL-006" }, Enumerable.Range(1, 4).Select(c => h.Cell(2, c).GetString()).ToArray());
        Assert.True(h.Cell(3, 1).IsEmpty());
    }

    [Fact] // CA-12 de la HU-03: cuatro hojas, 6 accionistas, 72 cuotas, 2 rechazos y valores numéricos exactos
    public void Exportacion_de_cuatro_hojas()
    {
        using var libro = Abrir(Generador.Exportacion(CorridaPrueba()));
        Assert.Equal(new[] { "Resumen", "Accionistas", "Cuotas", "Rechazos" }, libro.Worksheets.Select(w => w.Name).ToArray());

        var a = libro.Worksheet("Accionistas");
        Assert.Equal(6, a.LastRowUsed()!.RowNumber() - 1);
        Assert.Equal("Fila", a.Cell(1, 1).GetString());
        Assert.False(Enumerable.Range(1, 14).Any(c => a.Cell(1, c).GetString() == "Nombre")); // el archivo no trae nombres
        var d = a.Row(2);
        Assert.Equal("ID-0001", d.Cell(2).GetString());
        Assert.Equal(XLDataType.Number, d.Cell(8).DataType);
        Assert.Equal(180_000_000d, d.Cell(8).GetDouble());
        Assert.Equal(13_500_000d, d.Cell(9).GetDouble());
        Assert.Equal(165_750_000d, d.Cell(11).GetDouble());
        Assert.Contains("R11 DICHA (SD-01)", d.Cell(13).GetString());

        var q = libro.Worksheet("Cuotas");
        Assert.Equal(72, q.LastRowUsed()!.RowNumber() - 1);
        Assert.Equal(13_125_000d, q.Cell(2, 7).GetDouble());
        Assert.Equal(13_875_000d, q.Cell(3, 7).GetDouble());

        var r = libro.Worksheet("Rechazos");
        Assert.Equal(2, r.LastRowUsed()!.RowNumber() - 1);
        Assert.Equal("Formulario", r.Cell(2, 3).GetString());
        Assert.Equal("RET-007", r.Cell(3, 5).GetString());

        var res = libro.Worksheet("Resumen");
        var texto = string.Join("|", res.RowsUsed().Select(x => x.Cell(1).GetString() + "=" + x.Cell(2).GetString()));
        Assert.Contains("Total neto a pagar=1969473805", texto);
        Assert.Contains(GeneradorArchivos.AvisoSintetico, texto);

        // Sin fórmulas ni macros (RNF-06)
        Assert.All(libro.Worksheets, w => Assert.Empty(w.CellsUsed(c => c.HasFormula)));
    }

    [Fact] // CA-24 de la HU-03: el nombre, si viene, aparece en la hoja Accionistas
    public void Exportacion_con_nombre()
    {
        using var libro = Abrir(Generador.Exportacion(CorridaPrueba(conNombre: true)));
        var a = libro.Worksheet("Accionistas");
        Assert.Equal("Nombre", a.Cell(1, 3).GetString());
        Assert.Equal("Nombre Sintetico ID-0001", a.Cell(2, 3).GetString());
    }

    [Fact] // ARC-007 / RV-02: una corrida inconsistente no se exporta
    public void Corrida_inconsistente_se_rechaza()
    {
        var c = CorridaPrueba();
        var mala = c with { FilasPorEstado = c.FilasPorEstado with { Calculadas = 5 } };
        Assert.Equal("ARC-007", Assert.Throws<RechazoException>(() => Generador.Exportacion(mala)).Rechazo.Codigo);
        var netoMalo = c with { Totales = c.Totales with { Neto = 1m } };
        Assert.Equal("ARC-007", Assert.Throws<RechazoException>(() => Generador.Exportacion(netoMalo)).Rechazo.Codigo);
    }

    [Fact] // CA-20 de la HU-03: rechazos sin valores monetarios ni nombres
    public void Rechazos_de_la_corrida()
    {
        var rechazos = GeneradorArchivos.RechazosDe(CorridaPrueba(conNombre: true));
        Assert.Equal(new[] { "FORMULARIO", "SERVICIO" }, rechazos.Select(x => x.Origen).ToArray());
        using var libro = Abrir(Generador.Rechazos(rechazos));
        var h = libro.Worksheet("Rechazos");
        Assert.Equal(new[] { "Fila", "Identificación", "Origen", "Columna", "Código", "Motivo" }, Enumerable.Range(1, 6).Select(c => h.Cell(1, c).GetString()).ToArray());
        Assert.Equal(2, h.LastRowUsed()!.RowNumber() - 1);
        Assert.DoesNotContain("Nombre Sintetico", string.Join("|", h.CellsUsed().Select(c => c.GetString())));
    }
}

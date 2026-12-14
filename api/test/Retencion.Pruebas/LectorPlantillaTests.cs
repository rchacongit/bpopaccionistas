using ClosedXML.Excel;
using Retencion.Archivos;
using Retencion.Dominio;
using Xunit;

namespace Retencion.Pruebas;

public class LectorPlantillaTests
{
    private static string Codigo(byte[] xlsx, int max = 200) => Assert.Throws<RechazoException>(() => ArchivosHelper.Leer(xlsx, max)).Rechazo.Codigo;

    [Fact] // CA-04 de la HU-02: 7 filas válidas y 1 rechazada (concepto vacío)
    public void Vista_previa_del_archivo_de_prueba()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Prueba8Filas());
        Assert.Equal(8, l.TotalFilas);
        Assert.Equal(7, l.FilasValidas.Count);
        Assert.All(l.FilasValidas, f => Assert.Null(f.Nombre));
        var r = Assert.Single(l.FilasRechazadas);
        Assert.Equal((8, "ID-0007", "concepto_retencion", "FIL-006"), (r.Fila, r.Identificacion, r.Columna, r.Codigo));
        Assert.Equal("Contabilidad debe completarlo con RUT o carta", r.Motivo);
        Assert.Equal("1", l.VersionPlantilla);
        Assert.False(l.RequiereCuotasAval);
        var primera = l.FilasValidas[0];
        Assert.Equal((2, "ID-0001", 15_000_000L, "JURIDICA_DOMICILIADA", "CONCEPTO_7_5", false),
            (primera.Fila, primera.Identificacion, primera.NumeroAcciones, primera.TipoContribuyente, primera.ConceptoRetencion, primera.TrasladableYaAplicada));
    }

    [Fact] // AL-02: no es .xlsx o está dañado
    public void Archivo_que_no_es_xlsx()
    {
        Assert.Equal("ARC-001", Codigo("identificacion,nombre\nID-1,X"u8.ToArray()));
        Assert.Equal("ARC-001", Codigo([]));
    }

    [Fact] // LX-01: macros
    public void Archivo_con_macros_se_rechaza_aunque_la_extension_sea_xlsx()
    {
        Assert.Equal("ARC-002", Codigo(ArchivosHelper.ConMacros(ArchivosHelper.Prueba8Filas())));
    }

    [Fact] // AL-03 / CA-03: falta una columna obligatoria
    public void Falta_la_columna_concepto()
    {
        var sin = ArchivosHelper.Libro([["ID-1", null, 1_000L, "Natural Domiciliado", "No"]],
            ["identificacion", "nombre", "numero_acciones", "tipo_contribuyente", "trasladable_ya_aplicada"]);
        var e = Assert.Throws<RechazoException>(() => ArchivosHelper.Leer(sin));
        Assert.Equal("ARC-005", e.Rechazo.Codigo);
        Assert.Equal("Faltan columnas obligatorias: concepto_retencion", e.Rechazo.Motivo);
    }

    [Fact] // AL-03: falta la hoja Control o la versión no coincide
    public void Falta_la_hoja_control_o_la_version_no_coincide()
    {
        var fila = new object?[] { "ID-1", null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "No" };
        Assert.Equal("ARC-004", Codigo(ArchivosHelper.Libro([fila], conControl: false)));
        Assert.Equal("ARC-004", Codigo(ArchivosHelper.Libro([fila], version: "2")));
    }

    [Fact] // AL-04: sin accionistas o por encima del máximo
    public void Sin_accionistas_o_demasiadas_filas()
    {
        Assert.Equal("ARC-006", Codigo(ArchivosHelper.Libro([])));
        var filas = Enumerable.Range(1, 4).Select(i => new object?[] { $"ID-{i}", null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "No" });
        Assert.Equal("ARC-006", Codigo(ArchivosHelper.Libro(filas), max: 3));
        Assert.Equal(4, ArchivosHelper.Leer(ArchivosHelper.Libro(filas), 4).FilasValidas.Count);
    }

    [Fact] // AL-05
    public void Identificacion_vacia_y_acciones_invalidas()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Libro(
        [
            [null, null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
            ["ID-2", null, 0L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
            ["ID-3", null, 1.5d, "Natural Domiciliado", ">300 UVT - 10%", "No"],
            ["ID-4", null, "mil", "Natural Domiciliado", ">300 UVT - 10%", "No"],
        ]));
        Assert.Empty(l.FilasValidas);
        Assert.Equal(new[] { "FIL-001", "FIL-004", "FIL-004", "FIL-004" }, l.FilasRechazadas.Select(r => r.Codigo).ToArray());
    }

    [Fact] // AL-07 y AL-08
    public void Tipo_concepto_y_marca_fuera_de_la_lista()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Libro(
        [
            ["ID-1", null, 1_000L, "Otro tipo", ">300 UVT - 10%", "No"],
            ["ID-2", null, 1_000L, "Natural Domiciliado", "Otro concepto", "No"],
            ["ID-3", null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "Quizás"],
            ["ID-4", null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", null],
        ]));
        Assert.Equal(new[] { "FIL-005", "FIL-007", "FIL-008", "FIL-008" }, l.FilasRechazadas.Select(r => r.Codigo).ToArray());
    }

    [Fact] // AL-09 / CA-10: identificación repetida; se rechazan todas sus filas
    public void Identificacion_repetida()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Libro(
        [
            ["ID-0001", null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
            ["ID-0001", null, 2_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
            ["ID-0002", null, 3_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
        ]));
        Assert.Single(l.FilasValidas);
        Assert.Equal("ID-0002", l.FilasValidas[0].Identificacion);
        Assert.Equal(2, l.FilasRechazadas.Count);
        Assert.All(l.FilasRechazadas, r => { Assert.Equal("FIL-002", r.Codigo); Assert.Equal("Identificación repetida en las filas 2 y 3", r.Motivo); });
    }

    [Fact] // CA-21 / RF-06 / AL-17: normalización
    public void Normalizacion_de_valores()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Libro(
        [
            ["ID-1", "  Nombre Sintetico  ", 1_000L, "juridica domiciliado ", 0.075d, "SI"],
            [123456789L, null, 2_000L, "JURÍDICA NO DOMICILIADO", 0.1d, "no"],
            ["ID-3", null, 3_000L, "Juridica Domiciliado", 0.08d, "No"],
        ]));
        Assert.True(l.IncluyeNombre);
        Assert.Equal(2, l.FilasValidas.Count);
        Assert.Equal(("JURIDICA_DOMICILIADA", "CONCEPTO_7_5", true, "Nombre Sintetico"),
            (l.FilasValidas[0].TipoContribuyente, l.FilasValidas[0].ConceptoRetencion, l.FilasValidas[0].TrasladableYaAplicada, l.FilasValidas[0].Nombre));
        Assert.Equal(("123456789", "JURIDICA_NO_DOMICILIADA", "CONCEPTO_10"), (l.FilasValidas[1].Identificacion, l.FilasValidas[1].TipoContribuyente, l.FilasValidas[1].ConceptoRetencion));
        var r = Assert.Single(l.FilasRechazadas);
        Assert.Equal(("FIL-007", "Concepto no válido; use un valor de la lista"), (r.Codigo, r.Motivo));
    }

    [Fact] // CA-11 de la HU-02 / AL-10: Grupo Aval pide las cuotas
    public void Grupo_aval_marca_requiere_cuotas()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Libro([["ID-1", null, 1_000L, "Juridica Domiciliado", "Grupo Aval", "No"]]));
        Assert.True(l.RequiereCuotasAval);
    }

    [Fact] // LX-04: fórmula sin valor guardado
    public void Formula_sin_valor_calculado_rechaza_la_fila()
    {
        var xlsx = ArchivosHelper.Libro([["ID-1", null, 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"]],
            ajustar: h => h.Cell(2, 3).FormulaA1 = "500+500");
        var l = ArchivosHelper.Leer(xlsx);
        var r = Assert.Single(l.FilasRechazadas);
        Assert.Equal("FIL-009", r.Codigo);
        Assert.Equal("La celda C2 tiene una fórmula sin valor calculado; abra el archivo en Excel, guárdelo y cárguelo de nuevo", r.Motivo);
    }

    [Fact] // FIL-010
    public void Nombre_demasiado_largo()
    {
        var l = ArchivosHelper.Leer(ArchivosHelper.Libro([["ID-1", new string('X', 121), 1_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"]]));
        Assert.Equal("FIL-010", Assert.Single(l.FilasRechazadas).Codigo);
    }
}

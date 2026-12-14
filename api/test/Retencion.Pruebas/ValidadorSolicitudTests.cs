using System.Text.Json;
using Retencion.Dominio;
using Xunit;

namespace Retencion.Pruebas;

public class ValidadorSolicitudTests
{
    private static SolicitudCalculo Validar(string json) => ValidadorSolicitud.Validar(JsonDocument.Parse(json).RootElement, 2026);

    private static Rechazo Rechaza(string json) => Assert.Throws<RechazoException>(() => Validar(json)).Rechazo;

    private static string Acc(string identificacion = "\"ID-0001\"", string acciones = "15000000", string tipo = "\"JURIDICA_DOMICILIADA\"",
        string concepto = "\"CONCEPTO_7_5\"", string marca = "false") =>
        $$"""{"identificacion":{{identificacion}},"numero_acciones":{{acciones}},"tipo_contribuyente":{{tipo}},"concepto_retencion":{{concepto}},"trasladable_ya_aplicada":{{marca}}}""";

    [Fact]
    public void Solicitud_valida_se_convierte_a_modelo()
    {
        var s = Validar(Datos.Solicitud(Datos.AccionistaId0001));
        Assert.Equal("CORRIDA-20261211-001", s.IdCorrida);
        Assert.Equal(Datos.Parametros(), s.Distribucion);
        Assert.Equal(new Accionista("ID-0001", 15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5, false), s.Accionista);
    }

    [Theory] // AL-01
    [InlineData("\"valor\":\"96000000000.00\"", "\"valor\":\"0\"")]
    public void AL01_dividendo_en_cero(string de, string a)
    {
        var r = Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace(de, a)));
        Assert.Equal("RET-001", r.Codigo);
    }

    [Fact]
    public void AL01_total_de_acciones_cero()
    {
        var r = Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace("\"total_acciones\":8000000000", "\"total_acciones\":0")));
        Assert.Equal("RET-001", r.Codigo);
    }

    [Fact] // AL-02
    public void AL02_sin_identificacion_o_acciones_no_positivas()
    {
        Assert.Equal("RET-004", Rechaza(Datos.Solicitud(Acc(identificacion: "\"\""))).Codigo);
        Assert.Equal("RET-004", Rechaza(Datos.Solicitud(Acc(acciones: "0"))).Codigo);
        Assert.Equal("RET-004", Rechaza(Datos.Solicitud(Acc(acciones: "-5"))).Codigo);
        Assert.Equal("RET-004", Rechaza(Datos.Solicitud(Acc(acciones: "1.5"))).Codigo);
    }

    [Fact] // AL-03 / R19: concepto vacío, sin adivinar un valor por defecto
    public void AL03_concepto_vacio()
    {
        var r = Rechaza(Datos.Solicitud(Acc(concepto: "\"\"")));
        Assert.Equal("RET-005", r.Codigo);
        Assert.Equal("Contabilidad debe completarlo con RUT o carta", r.Motivo);
        Assert.Equal("RET-005", Rechaza(Datos.Solicitud(Acc(concepto: "null"))).Codigo);
    }

    [Theory] // AL-03: combinaciones válidas de la sección 7
    [InlineData("JURIDICA_NO_DOMICILIADA", "CONCEPTO_7_5")]
    [InlineData("NATURAL_DOMICILIADA", "CONCEPTO_10")]
    [InlineData("JURIDICA_DOMICILIADA", "MAYOR_300_UVT_10")]
    [InlineData("JURIDICA_DOMICILIADA", "CONCEPTO_10")]
    public void AL03_combinacion_no_valida(string tipo, string concepto)
    {
        Assert.Equal("RET-006", Rechaza(Datos.Solicitud(Acc(tipo: $"\"{tipo}\"", concepto: $"\"{concepto}\""))).Codigo);
    }

    [Fact] // CA-06 de la HU-02 / SD-06
    public void Persona_natural_no_domiciliada_sin_regla_definida()
    {
        var r = Rechaza(Datos.Solicitud(Acc(tipo: "\"NATURAL_NO_DOMICILIADA\"", concepto: "\"CONCEPTO_10\"")));
        Assert.Equal("RET-007", r.Codigo);
        Assert.Contains("Sin regla definida", r.Motivo);
    }

    [Fact] // AL-04: falta un parámetro, nunca un valor por defecto
    public void AL04_falta_un_parametro()
    {
        var sinUvt = Datos.JsonDistribucion.Replace("\"uvt\":\"40000\",", "");
        var r = Rechaza(Datos.Solicitud(Datos.AccionistaId0001, sinUvt));
        Assert.Equal("RET-002", r.Codigo);
        Assert.Equal("distribucion.uvt", r.Campo);
        var sinTarifa = Datos.JsonDistribucion.Replace("\"concepto_7_5\":\"7.5\",", "");
        Assert.Equal("RET-002", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, sinTarifa)).Codigo);
    }

    [Fact]
    public void AL04_parametros_con_formato_no_valido()
    {
        Assert.Equal("RET-003", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace("\"ejercicio\":2026", "\"ejercicio\":2027"))).Codigo);
        Assert.Equal("RET-003", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace("\"numero_cuotas\":12", "\"numero_cuotas\":13"))).Codigo);
        Assert.Equal("RET-003", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace("\"concepto_10\":\"10\"", "\"concepto_10\":\"101\""))).Codigo);
        Assert.Equal("RET-003", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace("\"trasladable_total\":\"400000000.00\"", "\"trasladable_total\":\"-1\""))).Codigo);
        Assert.Equal("RET-003", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, Datos.JsonDistribucion.Replace("\"96000000000.00\"", "96000000000"))).Codigo);
    }

    [Fact] // AL-05
    public void AL05_sin_marca_de_trasladable()
    {
        var sin = """{"identificacion":"ID-0001","numero_acciones":15000000,"tipo_contribuyente":"JURIDICA_DOMICILIADA","concepto_retencion":"CONCEPTO_7_5"}""";
        Assert.Equal("RET-008", Rechaza(Datos.Solicitud(sin)).Codigo);
        Assert.Equal("RET-008", Rechaza(Datos.Solicitud(Acc(marca: "\"no\""))).Codigo);
    }

    [Fact] // SD-08 de la HU-02 / RET-010: el cálculo no admite el nombre
    public void El_nombre_del_accionista_no_se_admite()
    {
        var conNombre = """{"identificacion":"ID-0001","nombre":"Persona Sintetica","numero_acciones":15000000,"tipo_contribuyente":"JURIDICA_DOMICILIADA","concepto_retencion":"CONCEPTO_7_5","trasladable_ya_aplicada":false}""";
        var r = Rechaza(Datos.Solicitud(conNombre));
        Assert.Equal("RET-010", r.Codigo);
        Assert.DoesNotContain("Sintetica", r.Motivo);
    }

    [Fact] // AL-07 / RET-009
    public void Grupo_aval_exige_las_cuotas_de_su_trasladable()
    {
        var aval = Acc(concepto: "\"GRUPO_AVAL\"");
        var r = Rechaza(Datos.Solicitud(aval));
        Assert.Equal("RET-009", r.Codigo);
        Assert.Equal("distribucion.cuotas_trasladable_aval", r.Campo);
        var con12 = Datos.JsonDistribucion.Replace("\"trasladable_total\"", "\"cuotas_trasladable_aval\":12,\"trasladable_total\"");
        Assert.Equal(12, Validar(Datos.Solicitud(aval, con12)).Distribucion.CuotasTrasladableAval);
        var con6cuotas = con12.Replace("\"numero_cuotas\":12", "\"numero_cuotas\":6");
        Assert.Equal("RET-009", Rechaza(Datos.Solicitud(aval, con6cuotas)).Codigo);
        var invalido = Datos.JsonDistribucion.Replace("\"trasladable_total\"", "\"cuotas_trasladable_aval\":9,\"trasladable_total\"");
        Assert.Equal("RET-003", Rechaza(Datos.Solicitud(aval, invalido)).Codigo);
    }

    [Fact]
    public void Campos_adicionales_en_la_distribucion_se_rechazan()
    {
        var extra = Datos.JsonDistribucion.Replace("\"uvt\":\"40000\",", "\"uvt\":\"40000\",\"momento_descuento\":\"PRIMER_PAGO\",");
        Assert.Equal("RET-010", Rechaza(Datos.Solicitud(Datos.AccionistaId0001, extra)).Codigo);
    }

    [Fact]
    public void Normalizar_ignora_mayusculas_tildes_y_espacios()
    {
        Assert.Equal("juridica domiciliado", Catalogos.Normalizar("  JURÍDICA   Domiciliado "));
        Assert.Equal("si", Catalogos.Normalizar("Sí"));
    }
}

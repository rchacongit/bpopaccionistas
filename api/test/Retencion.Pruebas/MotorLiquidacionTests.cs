using Retencion.Dominio;
using Xunit;

namespace Retencion.Pruebas;

/// <summary>Criterios de aceptación de la HU-01 con las cifras sintéticas (RNF-10: cada criterio con su prueba).</summary>
public class MotorLiquidacionTests
{
    private static ResultadoLiquidacion Calcular(long acciones, TipoContribuyente t, ConceptoRetencion c, bool yaAplicada = false, ParametrosDistribucion? p = null) =>
        MotorLiquidacion.Liquidar(p ?? Datos.Parametros(), Datos.Accionista("ID-X", acciones, t, c, yaAplicada));

    [Fact] // CA-01
    public void Participacion_y_dividendos()
    {
        var r = Calcular(15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5);
        Assert.Equal(0.1875m, r.ParticipacionPorcentaje);
        Assert.Equal(180_000_000m, r.Anual.Dividendos);
        Assert.Equal(12, r.Cuotas.Count);
        Assert.All(r.Cuotas, c => Assert.Equal(15_000_000m, c.Dividendos));
    }

    [Fact] // CA-02
    public void Juridica_domiciliada_7_5()
    {
        var r = Calcular(15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5);
        Assert.Equal(13_500_000m, r.Anual.Retencion);
        Assert.Equal(750_000m, r.Anual.Trasladable);
        Assert.Equal(165_750_000m, r.Anual.Neto);
    }

    [Fact] // CA-03
    public void Juridica_no_domiciliada_10()
    {
        var r = Calcular(24_000_000, TipoContribuyente.JuridicaNoDomiciliada, ConceptoRetencion.Concepto10);
        Assert.Equal(288_000_000m, r.Anual.Dividendos);
        Assert.Equal(28_800_000m, r.Anual.Retencion);
        Assert.Equal(1_200_000m, r.Anual.Trasladable);
        Assert.Equal(258_000_000m, r.Anual.Neto);
    }

    [Theory] // CA-04
    [InlineData(90_000_000, ConceptoRetencion.ExentoPorNorma, 4_500_000, 1_075_500_000)]
    [InlineData(36_000_000, ConceptoRetencion.GrupoEmpresarial, 1_800_000, 430_200_000)]
    public void Exento_y_grupo_empresarial(long acciones, ConceptoRetencion concepto, long trasladable, long neto)
    {
        var r = Calcular(acciones, TipoContribuyente.JuridicaDomiciliada, concepto);
        Assert.Equal(0m, r.Anual.Retencion);
        Assert.Equal(trasladable, r.Anual.Trasladable);
        Assert.Equal(neto, r.Anual.Neto);
    }

    [Fact] // CA-06
    public void Persona_natural_sobre_el_umbral()
    {
        var r = Calcular(2_500_000, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10);
        Assert.Equal(30_000_000m, r.Anual.Dividendos);
        Assert.Equal(12_000_000m, r.Desglose.UmbralPesos);
        Assert.Equal(18_000_000m, r.Desglose.ExcesoUmbral);
        Assert.Equal(1_800_000m, r.Anual.Retencion);
        Assert.Equal(125_000m, r.Anual.Trasladable);
        Assert.Equal(28_075_000m, r.Anual.Neto);
    }

    [Fact] // CA-07
    public void Persona_natural_justo_por_debajo_del_umbral()
    {
        var r = Calcular(999_900, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10);
        Assert.Equal(11_998_800m, r.Anual.Dividendos);
        Assert.Equal(0m, r.Anual.Retencion);
        Assert.Equal(49_995m, r.Anual.Trasladable);
        Assert.Equal(11_948_805m, r.Anual.Neto);
    }

    [Fact] // AL-13: igual al umbral, retención cero (la condición es «mayor que»)
    public void Dividendo_exactamente_igual_al_umbral()
    {
        // 12.000.000 de dividendo anual: 1/8000 del total de 96.000.000.000 -> 1.000.000 acciones.
        var r = Calcular(1_000_000, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10);
        Assert.Equal(12_000_000m, r.Anual.Dividendos);
        Assert.Equal(0m, r.Anual.Retencion);
    }

    [Fact] // CA-08
    public void Trasladable_una_sola_vez()
    {
        var si = Calcular(15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5, yaAplicada: true);
        Assert.Equal(0m, si.Anual.Trasladable);
        Assert.Equal(166_500_000m, si.Anual.Neto);
        Assert.False(si.TrasladableAplicadaEnEstaRespuesta);
        var no = Calcular(15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5);
        Assert.True(no.TrasladableAplicadaEnEstaRespuesta);
    }

    [Fact] // CA-09: consistencia aritmética
    public void Consistencia_aritmetica_neto_y_suma_de_cuotas()
    {
        foreach (var (acciones, t, c) in new[]
        {
            (15_000_000L, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5),
            (2_500_000L, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10),
            (999_900L, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10),
        })
        {
            var r = Calcular(acciones, t, c);
            Assert.Equal(r.Anual.Dividendos - r.Anual.Retencion - r.Anual.Trasladable, r.Anual.Neto);
            Assert.Equal(r.Anual.Dividendos, r.Cuotas.Sum(x => x.Dividendos));
            Assert.Equal(r.Anual.Retencion, r.Cuotas.Sum(x => x.Retencion));
            Assert.Equal(r.Anual.Trasladable, r.Cuotas.Sum(x => x.Trasladable));
            Assert.Equal(r.Anual.Neto, r.Cuotas.Sum(x => x.Neto));
        }
    }

    [Fact] // CA-11: mes a mes (R29)
    public void Descuento_mes_a_mes()
    {
        var r = Calcular(15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5);
        Assert.Equal(new Cuota(1, 15_000_000m, 1_125_000m, 750_000m, 13_125_000m), r.Cuotas[0]);
        foreach (var c in r.Cuotas.Skip(1))
            Assert.Equal(new Cuota(c.Numero, 15_000_000m, 1_125_000m, 0m, 13_875_000m), c);
    }

    [Fact] // CA-05 / AL-07: Grupo Aval, retención 0 y trasladable fraccionada
    public void Grupo_aval_fracciona_la_trasladable_y_la_ultima_cuota_absorbe_el_residuo()
    {
        var r = MotorLiquidacion.Liquidar(Datos.Parametros(cuotasAval: 12), Datos.Accionista("ID-AV", 40_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.GrupoAval));
        Assert.Equal(0m, r.Anual.Retencion);
        Assert.Equal(2_000_000m, r.Anual.Trasladable);
        Assert.Equal(2_000_000m, r.Cuotas.Sum(c => c.Trasladable));
        Assert.All(r.Cuotas, c => Assert.True(c.Trasladable > 0m));
        Assert.Contains(r.ReglasAplicadas, g => g.Regla == "R30" && g.Estado == EstadoRegla.Dicha && g.Supuesto == "SD-04");
        var seis = MotorLiquidacion.Liquidar(Datos.Parametros(cuotasAval: 6), Datos.Accionista("ID-AV", 40_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.GrupoAval));
        Assert.All(seis.Cuotas.Take(6), c => Assert.True(c.Trasladable > 0m));
        Assert.All(seis.Cuotas.Skip(6), c => Assert.Equal(0m, c.Trasladable));
    }

    [Fact] // AL-06: ejercicio sin trasladable
    public void Sin_trasladable_total_calcula_con_cero()
    {
        var p = Datos.Parametros() with { TrasladableTotal = 0m };
        var r = MotorLiquidacion.Liquidar(p, Datos.Accionista("ID-1", 15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5));
        Assert.Equal(0m, r.Anual.Trasladable);
        Assert.False(r.TrasladableAplicadaEnEstaRespuesta);
    }

    [Fact] // CA-14: la UVT y las tarifas llegan como parámetro; cambian el resultado sin cambiar código
    public void Parametros_externos_cambian_el_resultado()
    {
        var p = Datos.Parametros() with { Tarifas = new TarifasPorConcepto(0m, 0m, 19m, 10m, 10m, 0m) };
        var r = MotorLiquidacion.Liquidar(p, Datos.Accionista("ID-1", 15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5));
        Assert.Equal(34_200_000m, r.Anual.Retencion);
        var u = Datos.Parametros() with { Uvt = 20_000 };
        var n = MotorLiquidacion.Liquidar(u, Datos.Accionista("ID-5", 2_500_000, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10));
        Assert.Equal(6_000_000m, n.Desglose.UmbralPesos);
        Assert.Equal(2_400_000m, n.Anual.Retencion);
    }

    [Fact] // CA-15: la misma entrada produce siempre el mismo resultado
    public void Repetibilidad()
    {
        var a = Calcular(2_500_000, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10);
        var b = Calcular(2_500_000, TipoContribuyente.NaturalDomiciliada, ConceptoRetencion.Mayor300Uvt10);
        Assert.Equal(a.Anual, b.Anual);
        Assert.Equal(a.Cuotas, b.Cuotas);
    }

    [Fact] // Dividendo por acción mensual: año = valor × acciones × 12 (Hipótesis, PA-05)
    public void Dividendo_por_accion_mensual()
    {
        var p = Datos.Parametros() with { Dividendo = new Dividendo(FormaDividendo.DividendoAccionMensual, 1m) };
        var r = MotorLiquidacion.Liquidar(p, Datos.Accionista("ID-1", 15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5));
        Assert.Equal(180_000_000m, r.Anual.Dividendos);
    }

    [Fact] // RV-03 / CA-15: el resultado trae reglas con estado; R11 Dicha con supuesto, R29 Confirmada
    public void Reglas_aplicadas_con_su_estado()
    {
        var r = Calcular(15_000_000, TipoContribuyente.JuridicaDomiciliada, ConceptoRetencion.Concepto7_5);
        Assert.Contains(r.ReglasAplicadas, g => g.Regla == "R11" && g.Estado == EstadoRegla.Dicha && g.Supuesto == "SD-01");
        Assert.Contains(r.ReglasAplicadas, g => g.Regla == "R29" && g.Estado == EstadoRegla.Confirmada);
    }

    [Fact]
    public void Formato_de_montos_como_texto_decimal()
    {
        Assert.Equal("180000000.00", Catalogos.Monto(180_000_000m));
        Assert.Equal("13500000.00", Catalogos.Monto(13_500_000.0000m));
        Assert.StartsWith("166666.6666666666", Catalogos.Monto(2_000_000m / 12m));
        Assert.Equal("0.1875", Catalogos.Porcentaje(0.187500m));
        Assert.Equal("7.5", Catalogos.Porcentaje(7.50m));
        Assert.Equal("0", Catalogos.Porcentaje(0m));
    }
}

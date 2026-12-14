namespace Retencion.Dominio;

public enum TipoContribuyente { JuridicaDomiciliada, JuridicaNoDomiciliada, NaturalDomiciliada, NaturalNoDomiciliada }

public enum ConceptoRetencion { ExentoPorNorma, GrupoEmpresarial, Concepto7_5, Concepto10, Mayor300Uvt10, GrupoAval }

public enum FormaDividendo { DividendosAnio, DividendoAccionMensual }

public sealed record Dividendo(FormaDividendo Forma, decimal Valor);

/// <summary>Tarifa en porcentaje (7.5 es 7,5 %) de cada concepto. Siempre parámetro (R11; CA-14 de la HU-01).</summary>
public sealed record TarifasPorConcepto(
    decimal ExentoPorNorma, decimal GrupoEmpresarial, decimal Concepto7_5,
    decimal Concepto10, decimal Mayor300Uvt10, decimal GrupoAval)
{
    public decimal De(ConceptoRetencion c) => c switch
    {
        ConceptoRetencion.ExentoPorNorma => ExentoPorNorma,
        ConceptoRetencion.GrupoEmpresarial => GrupoEmpresarial,
        ConceptoRetencion.Concepto7_5 => Concepto7_5,
        ConceptoRetencion.Concepto10 => Concepto10,
        ConceptoRetencion.Mayor300Uvt10 => Mayor300Uvt10,
        ConceptoRetencion.GrupoAval => GrupoAval,
        _ => throw new ArgumentOutOfRangeException(nameof(c)),
    };
}

public sealed record ParametrosDistribucion(
    string IdDistribucion, int Ejercicio, DateOnly FechaCorte, Dividendo Dividendo, long TotalAcciones,
    int NumeroCuotas, long Uvt, int UmbralUvt, TarifasPorConcepto Tarifas, decimal TrasladableTotal,
    int? CuotasTrasladableAval);

public sealed record Accionista(
    string Identificacion, long NumeroAcciones, TipoContribuyente Tipo, ConceptoRetencion Concepto, bool TrasladableYaAplicada);

public sealed record SolicitudCalculo(string? IdCorrida, ParametrosDistribucion Distribucion, Accionista Accionista);

public sealed record ValoresPeriodo(decimal Dividendos, decimal Retencion, decimal Trasladable, decimal Neto);

public sealed record Cuota(int Numero, decimal Dividendos, decimal Retencion, decimal Trasladable, decimal Neto);

public sealed record Desglose(decimal BaseRetencion, decimal TarifaAplicadaPorcentaje, decimal? UmbralPesos, decimal? ExcesoUmbral);

public enum EstadoRegla { Confirmada, Dicha, Hipotesis, Desconocida }

public sealed record ReglaAplicada(string Regla, string Descripcion, EstadoRegla Estado, string? Supuesto = null);

public sealed record ResultadoLiquidacion(
    decimal ParticipacionPorcentaje, ValoresPeriodo Anual, Desglose Desglose, IReadOnlyList<Cuota> Cuotas,
    bool TrasladableAplicadaEnEstaRespuesta, IReadOnlyList<ReglaAplicada> ReglasAplicadas);

/// <summary>Rechazo con código y motivo en español (catálogo SOL, RET, ARC y TEC del contrato).</summary>
public sealed record Rechazo(string Codigo, string Titulo, string Motivo, int Estado = 422, string? Campo = null, string? Regla = null);

public sealed class RechazoException(Rechazo rechazo) : Exception(rechazo.Motivo)
{
    public Rechazo Rechazo { get; } = rechazo;
}

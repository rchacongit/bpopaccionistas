namespace Retencion.Archivos;

public sealed record FilaLeida(
    int Fila, string Identificacion, string? Nombre, long NumeroAcciones, string TipoContribuyente,
    string ConceptoRetencion, bool TrasladableYaAplicada);

public sealed record RechazoFila(int Fila, string? Identificacion, string Columna, string Codigo, string Motivo);

public sealed record LecturaArchivo(
    string VersionPlantilla, bool IncluyeNombre, int TotalFilas, bool RequiereCuotasAval,
    IReadOnlyList<FilaLeida> FilasValidas, IReadOnlyList<RechazoFila> FilasRechazadas);

public sealed record RechazoCorrida(int Fila, string? Identificacion, string Origen, string? Columna, string Codigo, string Motivo);

public sealed record CuotaExportada(int Numero, decimal Dividendos, decimal Retencion, decimal Trasladable, decimal Neto);

public sealed record ReglaExportada(string Regla, string Estado, string? Supuesto);

public sealed record ResultadoExportado(
    decimal ParticipacionPorcentaje, decimal Dividendos, decimal Retencion, decimal Trasladable, decimal Neto,
    bool TrasladableAplicadaEnEstaRespuesta, IReadOnlyList<CuotaExportada> Cuotas, IReadOnlyList<ReglaExportada> Reglas);

public sealed record FilaCorridaExportada(
    int Fila, string? Identificacion, string? Nombre, long? NumeroAcciones, string? TipoContribuyente, string? ConceptoRetencion,
    string Estado, string? Columna, string? Codigo, string? Motivo, ResultadoExportado? Resultado);

public sealed record FilasPorEstado(int Total, int Calculadas, int RechazadasFormulario, int RechazadasServicio, int ErrorTecnico, int Pendientes);

public sealed record TotalesCorrida(decimal Dividendos, decimal Retencion, decimal Trasladable, decimal Neto);

public sealed record ComparacionCobertura(decimal Corrida, decimal Distribucion, decimal Diferencia);

public sealed record CoberturaCorrida(long AccionesCorrida, decimal ParticipacionCorridaPorcentaje, ComparacionCobertura Dividendos, ComparacionCobertura Trasladable);

/// <summary>Parámetros que muestra la hoja «Resumen»; el servicio no recalcula: escribe lo que recibe.</summary>
public sealed record ParametrosExportados(
    string IdDistribucion, int Ejercicio, string FechaCorte, string FormaDividendo, string ValorDividendo, long TotalAcciones,
    int NumeroCuotas, string Uvt, int UmbralUvt, IReadOnlyList<KeyValuePair<string, string>> Tarifas, string TrasladableTotal);

public sealed record CorridaExportada(
    string IdCorrida, DateTimeOffset FechaHoraCorrida, bool DatosSinteticos, ParametrosExportados Parametros,
    IReadOnlyList<FilaCorridaExportada> Filas, FilasPorEstado FilasPorEstado, TotalesCorrida Totales, CoberturaCorrida Cobertura);

using Retencion.Dominio;

namespace Retencion.Pruebas;

/// <summary>Parámetros y casos sintéticos de la HU-01 (sección 8): UVT 40.000, umbral 12.000.000, dividendos anuales
/// 96.000.000.000, trasladable total 400.000.000,00, total de acciones 8.000.000.000, 12 cuotas, mes a mes.</summary>
public static class Datos
{
    public static ParametrosDistribucion Parametros(int? cuotasAval = null, long totalAcciones = 8_000_000_000, int cuotas = 12) => new(
        "DIV-2026-DEMO", 2026, new DateOnly(2026, 12, 1), new Dividendo(FormaDividendo.DividendosAnio, 96_000_000_000.00m), totalAcciones, cuotas,
        40_000, 300, new TarifasPorConcepto(0m, 0m, 7.5m, 10m, 10m, 0m), 400_000_000.00m, cuotasAval);

    public static Accionista Accionista(string id, long acciones, TipoContribuyente t, ConceptoRetencion c, bool yaAplicada = false) =>
        new(id, acciones, t, c, yaAplicada);

    public const string JsonDistribucion = """
        {"id_distribucion":"DIV-2026-DEMO","ejercicio":2026,"fecha_corte":"2026-12-01",
         "dividendo":{"forma":"DIVIDENDOS_ANIO","valor":"96000000000.00"},"total_acciones":8000000000,"numero_cuotas":12,
         "uvt":"40000","umbral_uvt":300,
         "tarifas":{"exento_por_norma":"0","grupo_empresarial":"0","concepto_7_5":"7.5","concepto_10":"10","mayor_300_uvt_10":"10","grupo_aval":"0"},
         "trasladable_total":"400000000.00"}
        """;

    public static string Solicitud(string accionistaJson, string? distribucionJson = null) =>
        $$"""{"id_corrida":"CORRIDA-20261211-001","distribucion":{{distribucionJson ?? JsonDistribucion}},"accionista":{{accionistaJson}}}""";

    public const string AccionistaId0001 =
        """{"identificacion":"ID-0001","numero_acciones":15000000,"tipo_contribuyente":"JURIDICA_DOMICILIADA","concepto_retencion":"CONCEPTO_7_5","trasladable_ya_aplicada":false}""";
}

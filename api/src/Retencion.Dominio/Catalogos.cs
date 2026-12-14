using System.Globalization;
using System.Text;

namespace Retencion.Dominio;

/// <summary>Códigos del contrato, textos del Excel de Contabilidad y formatos de texto decimal (ADR-04).</summary>
public static class Catalogos
{
    public const string VersionCalculo = "0.2.0";

    public static readonly IReadOnlyDictionary<TipoContribuyente, string> CodigoTipo = new Dictionary<TipoContribuyente, string>
    {
        [TipoContribuyente.JuridicaDomiciliada] = "JURIDICA_DOMICILIADA",
        [TipoContribuyente.JuridicaNoDomiciliada] = "JURIDICA_NO_DOMICILIADA",
        [TipoContribuyente.NaturalDomiciliada] = "NATURAL_DOMICILIADA",
        [TipoContribuyente.NaturalNoDomiciliada] = "NATURAL_NO_DOMICILIADA",
    };

    public static readonly IReadOnlyDictionary<ConceptoRetencion, string> CodigoConcepto = new Dictionary<ConceptoRetencion, string>
    {
        [ConceptoRetencion.ExentoPorNorma] = "EXENTO_POR_NORMA",
        [ConceptoRetencion.GrupoEmpresarial] = "GRUPO_EMPRESARIAL",
        [ConceptoRetencion.Concepto7_5] = "CONCEPTO_7_5",
        [ConceptoRetencion.Concepto10] = "CONCEPTO_10",
        [ConceptoRetencion.Mayor300Uvt10] = "MAYOR_300_UVT_10",
        [ConceptoRetencion.GrupoAval] = "GRUPO_AVAL",
    };

    public static bool TryTipo(string? codigo, out TipoContribuyente tipo)
    {
        foreach (var (k, v) in CodigoTipo) if (v == codigo) { tipo = k; return true; }
        tipo = default; return false;
    }

    public static bool TryConcepto(string? codigo, out ConceptoRetencion concepto)
    {
        foreach (var (k, v) in CodigoConcepto) if (v == codigo) { concepto = k; return true; }
        concepto = default; return false;
    }

    /// <summary>Combinaciones válidas de tipo y concepto (sección 7 de la HU-01). GRUPO_AVAL es Hipótesis.</summary>
    public static bool CombinacionValida(TipoContribuyente t, ConceptoRetencion c) => t switch
    {
        TipoContribuyente.JuridicaDomiciliada => c is ConceptoRetencion.ExentoPorNorma or ConceptoRetencion.GrupoEmpresarial
            or ConceptoRetencion.Concepto7_5 or ConceptoRetencion.GrupoAval,
        TipoContribuyente.JuridicaNoDomiciliada => c == ConceptoRetencion.Concepto10,
        TipoContribuyente.NaturalDomiciliada => c == ConceptoRetencion.Mayor300Uvt10,
        _ => false,
    };

    // ---- Formatos de texto decimal: punto decimal, sin separadores de miles ----

    /// <summary>Pesos con al menos 2 decimales y sin ceros a la derecha adicionales; sin redondear.</summary>
    public static string Monto(decimal d) => d.ToString("0.00##########################", CultureInfo.InvariantCulture);

    /// <summary>Porcentajes y tarifas: sin ceros a la derecha ("7.5", "10", "0.1875").</summary>
    public static string Porcentaje(decimal d) => d.ToString("0.############################", CultureInfo.InvariantCulture);

    /// <summary>Compara textos sin distinguir mayúsculas, tildes ni espacios sobrantes (RF-06 de la HU-02).</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in descompuesto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return string.Join(' ', sb.ToString().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}

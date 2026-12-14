using System.IO.Compression;
using ClosedXML.Excel;
using Retencion.Dominio;

namespace Retencion.Archivos;

/// <summary>
/// S-04: lee el archivo de accionistas (sección 8 de la ARQ-01). Solo .xlsx sin macros (LX-01), en memoria (LX-02),
/// con el valor que Excel guardó en cada celda y nunca recalculando fórmulas (LX-03, LX-04).
/// Valida estructura; las reglas de negocio las valida <c>POST /calculos</c> (RF-03 de la HU-02).
/// </summary>
public sealed class LectorPlantilla
{
    public const string HojaAccionistas = "Accionistas";
    public const string HojaControl = "Control";
    public const string VersionVigente = "1";
    public static readonly string[] Columnas = ["identificacion", "nombre", "numero_acciones", "tipo_contribuyente", "concepto_retencion", "trasladable_ya_aplicada"];
    private static readonly string[] Obligatorias = ["identificacion", "numero_acciones", "tipo_contribuyente", "concepto_retencion", "trasladable_ya_aplicada"];

    private static readonly Dictionary<string, string> Tipos = new()
    {
        ["juridica domiciliado"] = "JURIDICA_DOMICILIADA", ["juridica no domiciliado"] = "JURIDICA_NO_DOMICILIADA",
        ["natural domiciliado"] = "NATURAL_DOMICILIADA", ["natural no domiciliado"] = "NATURAL_NO_DOMICILIADA",
    };

    private static readonly Dictionary<string, string> Conceptos = new()
    {
        ["exento por norma"] = "EXENTO_POR_NORMA", ["grupo empresarial"] = "GRUPO_EMPRESARIAL", ["7,5%"] = "CONCEPTO_7_5",
        ["10%"] = "CONCEPTO_10", [">300 uvt - 10%"] = "MAYOR_300_UVT_10", ["grupo aval"] = "GRUPO_AVAL",
    };

    public LecturaArchivo Leer(Stream archivo, int maximoFilas)
    {
        using var memoria = new MemoryStream();
        archivo.CopyTo(memoria);
        VerificarFormato(memoria);
        memoria.Position = 0;

        XLWorkbook libro;
        try { libro = new XLWorkbook(memoria); }
        catch (Exception) { throw Rechazar("ARC-001", "Archivo no válido", "El archivo no es un .xlsx válido, está dañado o protegido con contraseña"); }

        using (libro)
        {
            if (!libro.TryGetWorksheet(HojaAccionistas, out var hoja) || !libro.TryGetWorksheet(HojaControl, out var control))
                throw Rechazar("ARC-004", "Plantilla no válida", "Falta la hoja «Accionistas» o la hoja «Control»");
            var version = TextoCelda(control.Cell(1, 2));
            if (TextoCelda(control.Cell(1, 1)) != "version_plantilla" || version != VersionVigente)
                throw Rechazar("ARC-004", "Versión de la plantilla no válida", $"La versión de la plantilla no coincide; se espera la versión {VersionVigente}");

            var ultimaColumna = hoja.LastColumnUsed()?.ColumnNumber() ?? 0;
            var columnas = new Dictionary<string, int>();
            for (int c = 1; c <= ultimaColumna; c++)
            {
                var nombre = Catalogos.Normalizar(TextoCelda(hoja.Cell(1, c)));
                if (nombre.Length > 0 && !columnas.ContainsKey(nombre)) columnas[nombre] = c;
            }
            var faltantes = Obligatorias.Where(o => !columnas.ContainsKey(o)).ToList();
            if (faltantes.Count > 0)
                throw Rechazar("ARC-005", "Faltan columnas obligatorias", $"Faltan columnas obligatorias: {string.Join(", ", faltantes)}");

            int ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 1;
            var filasConDatos = new List<int>();
            for (int f = 2; f <= ultimaFila; f++)
                if (Columnas.Any(n => columnas.TryGetValue(n, out int col) && !hoja.Cell(f, col).IsEmpty())) filasConDatos.Add(f);
            if (filasConDatos.Count == 0) throw Rechazar("ARC-006", "Archivo sin accionistas", "El archivo no trae accionistas");
            if (filasConDatos.Count > maximoFilas)
                throw Rechazar("ARC-006", "Demasiadas filas", $"El archivo supera el máximo de {maximoFilas} filas por carga");

            var validas = new List<FilaLeida>();
            var rechazos = new List<RechazoFila>();
            var identificacionesPorFila = new Dictionary<int, string>();
            bool incluyeNombre = columnas.ContainsKey("nombre");

            foreach (int f in filasConDatos)
            {
                var errores = new List<RechazoFila>();
                string? id = null; string? nombre = null; long acciones = 0; string? tipo = null, concepto = null; bool? marca = null;
                RechazoFila Err(string col, string codigo, string motivo) => new(f, id, col, codigo, motivo);

                // Identificación (AL-05, FIL-001 y FIL-003)
                var celdaId = hoja.Cell(f, columnas["identificacion"]);
                if (SinValor(celdaId)) errores.Add(Err("identificacion", "FIL-009", FormulaSinValor(celdaId)));
                else
                {
                    var texto = TextoLibre(celdaId);
                    if (string.IsNullOrWhiteSpace(texto)) errores.Add(Err("identificacion", "FIL-001", "Falta la identificación"));
                    else if (!System.Text.RegularExpressions.Regex.IsMatch(texto.Trim(), "^[0-9A-Za-z-]{1,20}$"))
                        errores.Add(Err("identificacion", "FIL-003", "La identificación admite hasta 20 caracteres: dígitos, letras y guion"));
                    else { id = texto.Trim(); identificacionesPorFila[f] = id; }
                }

                if (incluyeNombre)
                {
                    var celdaNombre = hoja.Cell(f, columnas["nombre"]);
                    if (SinValor(celdaNombre)) errores.Add(Err("nombre", "FIL-009", FormulaSinValor(celdaNombre)));
                    else
                    {
                        var n = TextoLibre(celdaNombre)?.Trim();
                        if (!string.IsNullOrEmpty(n))
                        {
                            if (n.Length > 120) errores.Add(Err("nombre", "FIL-010", "El nombre admite hasta 120 caracteres"));
                            else nombre = n;
                        }
                    }
                }

                // Número de acciones (celda numérica, entero mayor que cero)
                var celdaAcc = hoja.Cell(f, columnas["numero_acciones"]);
                if (SinValor(celdaAcc)) errores.Add(Err("numero_acciones", "FIL-009", FormulaSinValor(celdaAcc)));
                else
                {
                    var v = Valor(celdaAcc);
                    if (v.IsNumber && v.GetNumber() > 0 && v.GetNumber() == Math.Floor(v.GetNumber()) && v.GetNumber() <= 9007199254740991d)
                        acciones = (long)v.GetNumber();
                    else errores.Add(Err("numero_acciones", "FIL-004", "El número de acciones debe ser un entero mayor que cero"));
                }

                // Tipo de contribuyente (lista; RF-06)
                var celdaTipo = hoja.Cell(f, columnas["tipo_contribuyente"]);
                if (SinValor(celdaTipo)) errores.Add(Err("tipo_contribuyente", "FIL-009", FormulaSinValor(celdaTipo)));
                else if (!Tipos.TryGetValue(Catalogos.Normalizar(TextoLibre(celdaTipo)), out tipo))
                    errores.Add(Err("tipo_contribuyente", "FIL-005", "Tipo no válido; use un valor de la lista"));

                // Concepto (lista; 0,075 y 0,1 se leen como «7,5%» y «10%»; otro número se rechaza)
                var celdaConcepto = hoja.Cell(f, columnas["concepto_retencion"]);
                if (SinValor(celdaConcepto)) errores.Add(Err("concepto_retencion", "FIL-009", FormulaSinValor(celdaConcepto)));
                else
                {
                    var v = Valor(celdaConcepto);
                    if (v.IsNumber)
                    {
                        double n = v.GetNumber();
                        if (Math.Abs(n - 0.075) < 1e-9) concepto = "CONCEPTO_7_5";
                        else if (Math.Abs(n - 0.1) < 1e-9) concepto = "CONCEPTO_10";
                        else errores.Add(Err("concepto_retencion", "FIL-007", "Concepto no válido; use un valor de la lista"));
                    }
                    else
                    {
                        var t = Catalogos.Normalizar(TextoLibre(celdaConcepto));
                        if (t.Length == 0) errores.Add(Err("concepto_retencion", "FIL-006", "Contabilidad debe completarlo con RUT o carta"));
                        else if (!Conceptos.TryGetValue(t, out concepto))
                            errores.Add(Err("concepto_retencion", "FIL-007", "Concepto no válido; use un valor de la lista"));
                    }
                }

                // Marca de trasladable ya aplicada (Sí o No; nunca se asume)
                var celdaMarca = hoja.Cell(f, columnas["trasladable_ya_aplicada"]);
                if (SinValor(celdaMarca)) errores.Add(Err("trasladable_ya_aplicada", "FIL-009", FormulaSinValor(celdaMarca)));
                else
                {
                    var t = Catalogos.Normalizar(TextoLibre(celdaMarca));
                    if (t == "si") marca = true;
                    else if (t == "no") marca = false;
                    else errores.Add(Err("trasladable_ya_aplicada", "FIL-008", "Indique si la trasladable ya se aplicó (Sí o No)"));
                }

                if (errores.Count > 0) rechazos.AddRange(errores);
                else validas.Add(new FilaLeida(f, id!, nombre, acciones, tipo!, concepto!, marca!.Value));
            }

            // RF-05 / AL-09: identificación repetida; se rechazan todas sus filas.
            foreach (var grupo in identificacionesPorFila.GroupBy(p => p.Value).Where(g => g.Count() > 1))
            {
                var filasRepetidas = grupo.Select(p => p.Key).OrderBy(x => x).ToList();
                var lista = filasRepetidas.Count == 2
                    ? $"{filasRepetidas[0]} y {filasRepetidas[1]}"
                    : $"{string.Join(", ", filasRepetidas.Take(filasRepetidas.Count - 1))} y {filasRepetidas[^1]}";
                foreach (int f in filasRepetidas)
                {
                    validas.RemoveAll(v => v.Fila == f);
                    rechazos.RemoveAll(r => r.Fila == f && r.Codigo == "FIL-002");
                    rechazos.Add(new RechazoFila(f, grupo.Key, "identificacion", "FIL-002", $"Identificación repetida en las filas {lista}"));
                }
            }

            validas.Sort((a, b) => a.Fila.CompareTo(b.Fila));
            rechazos.Sort((a, b) => a.Fila.CompareTo(b.Fila));
            return new LecturaArchivo(version, incluyeNombre, filasConDatos.Count,
                validas.Any(v => v.ConceptoRetencion == "GRUPO_AVAL"), validas, rechazos);
        }
    }

    /// <summary>LX-01: .xlsx sin macros, aunque la extensión diga otra cosa.</summary>
    private static void VerificarFormato(MemoryStream memoria)
    {
        try
        {
            memoria.Position = 0;
            using var zip = new ZipArchive(memoria, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.GetEntry("[Content_Types].xml") is null || zip.GetEntry("xl/workbook.xml") is null)
                throw Rechazar("ARC-001", "Archivo no válido", "El archivo no es un .xlsx válido, está dañado o protegido con contraseña");
            if (zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)))
                throw Rechazar("ARC-002", "Archivo con macros", "El archivo trae macros; use un .xlsx sin macros");
        }
        catch (InvalidDataException)
        {
            throw Rechazar("ARC-001", "Archivo no válido", "El archivo no es un .xlsx válido, está dañado o protegido con contraseña");
        }
    }

    // LX-03: valor guardado, nunca el recálculo de la fórmula.
    private static XLCellValue Valor(IXLCell celda) => celda.HasFormula ? celda.CachedValue : celda.Value;

    // LX-04: fórmula sin valor guardado.
    private static bool SinValor(IXLCell celda) => celda.HasFormula && celda.CachedValue.IsBlank;

    private static string FormulaSinValor(IXLCell celda) =>
        $"La celda {celda.Address.ColumnLetter}{celda.Address.RowNumber} tiene una fórmula sin valor calculado; abra el archivo en Excel, guárdelo y cárguelo de nuevo";

    private static string TextoCelda(IXLCell celda)
    {
        var v = Valor(celda);
        return v.IsText ? v.GetText().Trim() : v.IsNumber ? v.GetNumber().ToString("0.###############", System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
    }

    // Identificaciones numéricas como texto (RF-06); el resto, el texto de la celda.
    private static string? TextoLibre(IXLCell celda)
    {
        var v = Valor(celda);
        if (v.IsBlank) return null;
        if (v.IsText) return v.GetText();
        if (v.IsNumber) return v.GetNumber().ToString("0.###############", System.Globalization.CultureInfo.InvariantCulture);
        return v.ToString();
    }

    private static RechazoException Rechazar(string codigo, string titulo, string motivo) =>
        new(new Rechazo(codigo, titulo, motivo, 422, null, "AL-02 a AL-04 de la HU-02"));
}

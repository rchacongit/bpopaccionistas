using ClosedXML.Excel;
using Retencion.Dominio;

namespace Retencion.Archivos;

/// <summary>
/// S-04: genera la plantilla (A-01), los errores de carga (A-05), la exportación de cuatro hojas (V-08) y los
/// rechazos (V-09). Los montos se escriben como celdas numéricas con formato de dos decimales, sin fórmulas ni
/// macros (LX-08, RNF-06 de la HU-03); cada hoja declara que los datos son sintéticos.
/// </summary>
public sealed class GeneradorArchivos
{
    public const string AvisoSintetico = "Datos sintéticos; reglas en estado Dicha o Desconocida señaladas.";
    private const string FormatoPesos = "#,##0.00";

    private static readonly string[] ListaTipos = ["Juridica Domiciliado", "Juridica No Domiciliado", "Natural Domiciliado", "Natural No Domiciliado"];
    private static readonly string[] ListaConceptos = ["Exento por norma", "Grupo Empresarial", "7,5%", "10%", ">300 UVT - 10%", "Grupo Aval"];
    private static readonly string[] ListaMarca = ["Sí", "No"];

    // ---- A-01: plantilla ----
    public byte[] Plantilla(int maximoFilas)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet(LectorPlantilla.HojaAccionistas);
        for (int i = 0; i < LectorPlantilla.Columnas.Length; i++)
        {
            var c = hoja.Cell(1, i + 1);
            c.Value = LectorPlantilla.Columnas[i];
            c.Style.Font.Bold = true;
        }
        hoja.Columns().AdjustToContents();

        // Las listas viven en una hoja oculta porque los conceptos traen comas («7,5%»).
        var listas = libro.AddWorksheet("Listas");
        Llenar(listas, 1, ListaTipos);
        Llenar(listas, 2, ListaConceptos);
        Llenar(listas, 3, ListaMarca);
        listas.Visibility = XLWorksheetVisibility.Hidden;

        int ultima = Math.Max(maximoFilas, 1) + 1;
        hoja.Range(2, 4, ultima, 4).CreateDataValidation().List(listas.Range(1, 1, ListaTipos.Length, 1));
        hoja.Range(2, 5, ultima, 5).CreateDataValidation().List(listas.Range(1, 2, ListaConceptos.Length, 2));
        hoja.Range(2, 6, ultima, 6).CreateDataValidation().List(listas.Range(1, 3, ListaMarca.Length, 3));

        var control = libro.AddWorksheet(LectorPlantilla.HojaControl);
        control.Cell(1, 1).Value = "version_plantilla";
        control.Cell(1, 2).Value = LectorPlantilla.VersionVigente;
        return Guardar(libro);
    }

    // ---- A-05: errores de la vista previa ----
    public byte[] ErroresCarga(IReadOnlyList<RechazoFila> rechazos)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Errores");
        Encabezado(hoja, "Fila", "Identificación", "Columna", "Código", "Motivo");
        int f = 2;
        foreach (var r in rechazos)
        {
            hoja.Cell(f, 1).Value = r.Fila;
            hoja.Cell(f, 2).Value = r.Identificacion ?? string.Empty;
            hoja.Cell(f, 3).Value = r.Columna;
            hoja.Cell(f, 4).Value = r.Codigo;
            hoja.Cell(f, 5).Value = r.Motivo;
            f++;
        }
        hoja.Cell(1, 7).Value = AvisoSintetico;
        hoja.Columns().AdjustToContents();
        return Guardar(libro);
    }

    // ---- V-09: rechazos de la corrida ----
    public byte[] Rechazos(IReadOnlyList<RechazoCorrida> rechazos) => Guardar(libro => HojaRechazos(libro, rechazos));

    // ---- V-08: exportación de cuatro hojas ----
    /// <summary>Verifica que la corrida sea consistente (RV-02); si no, lanza ARC-007.</summary>
    public static void VerificarConsistencia(CorridaExportada c)
    {
        var e = c.FilasPorEstado;
        int calculadas = c.Filas.Count(f => f.Estado == "CALCULADO");
        int formulario = c.Filas.Count(f => f.Estado == "RECHAZADO_FORMULARIO");
        int servicio = c.Filas.Count(f => f.Estado == "RECHAZADO_SERVICIO");
        int tecnico = c.Filas.Count(f => f.Estado == "ERROR_TECNICO");
        int pendientes = c.Filas.Count(f => f.Estado == "PENDIENTE");
        bool ok = e.Total == c.Filas.Count && e.Total == e.Calculadas + e.RechazadasFormulario + e.RechazadasServicio + e.ErrorTecnico + e.Pendientes
            && e.Calculadas == calculadas && e.RechazadasFormulario == formulario && e.RechazadasServicio == servicio
            && e.ErrorTecnico == tecnico && e.Pendientes == pendientes
            && c.Totales.Neto == c.Totales.Dividendos - c.Totales.Retencion - c.Totales.Trasladable
            && c.Filas.Where(f => f.Estado == "CALCULADO").All(f => f.Resultado is not null && f.Identificacion is not null);
        if (!ok)
            throw new RechazoException(new Rechazo("ARC-007", "Corrida no consistente",
                "La corrida enviada a exportar no es consistente: la suma de filas por estado no coincide o el neto no cuadra", 422, null, "RV-02 de la HU-03"));
    }

    public byte[] Exportacion(CorridaExportada c)
    {
        VerificarConsistencia(c);
        using var libro = new XLWorkbook();

        // Resumen
        var r = libro.AddWorksheet("Resumen");
        int fila = 1;
        void Par(string k, object? v, bool pesos = false)
        {
            r.Cell(fila, 1).Value = k;
            var celda = r.Cell(fila, 2);
            switch (v)
            {
                case decimal d: celda.Value = (double)d; if (pesos) celda.Style.NumberFormat.Format = FormatoPesos; break;
                case int i: celda.Value = (double)i; break;
                case long l: celda.Value = (double)l; break;
                default: celda.Value = v?.ToString() ?? string.Empty; break;
            }
            fila++;
        }
        Par("Identificador de la corrida", c.IdCorrida);
        Par("Fecha y hora de la corrida", c.FechaHoraCorrida.ToString("dd/MM/yyyy HH:mm"));
        Par("Aviso", AvisoSintetico);
        Par("Distribución", c.Parametros.IdDistribucion);
        Par("Ejercicio", c.Parametros.Ejercicio);
        Par("Fecha de corte", c.Parametros.FechaCorte);
        Par("Forma del dividendo", c.Parametros.FormaDividendo);
        Par("Valor del dividendo (texto decimal)", c.Parametros.ValorDividendo);
        Par("Total de acciones", c.Parametros.TotalAcciones);
        Par("Número de cuotas", c.Parametros.NumeroCuotas);
        Par("UVT", c.Parametros.Uvt);
        Par("Umbral en UVT", c.Parametros.UmbralUvt);
        foreach (var t in c.Parametros.Tarifas) Par($"Tarifa {t.Key} (%)", t.Value);
        Par("Trasladable total (texto decimal)", c.Parametros.TrasladableTotal);
        Par("Filas: total", c.FilasPorEstado.Total);
        Par("Filas: calculadas", c.FilasPorEstado.Calculadas);
        Par("Filas: rechazadas por el formulario", c.FilasPorEstado.RechazadasFormulario);
        Par("Filas: rechazadas por el servicio", c.FilasPorEstado.RechazadasServicio);
        Par("Filas: error técnico", c.FilasPorEstado.ErrorTecnico);
        Par("Filas: pendientes", c.FilasPorEstado.Pendientes);
        Par("Total dividendos", c.Totales.Dividendos, true);
        Par("Total retención en la fuente", c.Totales.Retencion, true);
        Par("Total trasladable", c.Totales.Trasladable, true);
        Par("Total neto a pagar", c.Totales.Neto, true);
        Par("Cobertura: acciones de la corrida", c.Cobertura.AccionesCorrida);
        Par("Cobertura: participación de la corrida (%)", c.Cobertura.ParticipacionCorridaPorcentaje);
        Par("Dividendos: corrida", c.Cobertura.Dividendos.Corrida, true);
        Par("Dividendos: distribución", c.Cobertura.Dividendos.Distribucion, true);
        Par("Dividendos: diferencia", c.Cobertura.Dividendos.Diferencia, true);
        Par("Trasladable: corrida", c.Cobertura.Trasladable.Corrida, true);
        Par("Trasladable: total de la distribución", c.Cobertura.Trasladable.Distribucion, true);
        Par("Trasladable: diferencia", c.Cobertura.Trasladable.Diferencia, true);
        r.Columns().AdjustToContents();

        // Accionistas: una fila por accionista calculado
        var calculadas = c.Filas.Where(f => f.Estado == "CALCULADO").OrderBy(f => f.Fila).ToList();
        bool conNombre = calculadas.Any(f => !string.IsNullOrEmpty(f.Nombre));
        var a = libro.AddWorksheet("Accionistas");
        var encabezados = new List<string> { "Fila", "Identificación" };
        if (conNombre) encabezados.Add("Nombre");
        encabezados.AddRange(["Tipo de contribuyente", "Concepto", "Acciones", "Participación (%)", "Dividendos del año", "Retención del año",
            "Trasladable", "Neto del año", "Trasladable aplicada en esta respuesta", "Reglas no confirmadas", "Estado"]);
        Encabezado(a, encabezados.ToArray());
        int fa = 2;
        foreach (var f in calculadas)
        {
            var res = f.Resultado!;
            int col = 1;
            a.Cell(fa, col++).Value = f.Fila;
            a.Cell(fa, col++).Value = f.Identificacion;
            if (conNombre) a.Cell(fa, col++).Value = f.Nombre ?? string.Empty;
            a.Cell(fa, col++).Value = f.TipoContribuyente ?? string.Empty;
            a.Cell(fa, col++).Value = f.ConceptoRetencion ?? string.Empty;
            a.Cell(fa, col++).Value = (double)(f.NumeroAcciones ?? 0);
            a.Cell(fa, col++).Value = (double)res.ParticipacionPorcentaje;
            foreach (var v in new[] { res.Dividendos, res.Retencion, res.Trasladable, res.Neto })
            {
                var cel = a.Cell(fa, col++);
                cel.Value = (double)v;
                cel.Style.NumberFormat.Format = FormatoPesos;
            }
            a.Cell(fa, col++).Value = res.TrasladableAplicadaEnEstaRespuesta ? "Sí" : "No";
            a.Cell(fa, col++).Value = string.Join(", ", res.Reglas.Where(g => g.Estado != "CONFIRMADA" || g.Supuesto is not null)
                .Select(g => $"{g.Regla} {g.Estado}{(g.Supuesto is null ? "" : " (" + g.Supuesto + ")")}"));
            a.Cell(fa, col++).Value = "Calculado";
            fa++;
        }
        a.Cell(1, encabezados.Count + 2).Value = AvisoSintetico;
        a.Columns().AdjustToContents();

        // Cuotas: una fila por accionista calculado y cuota
        var q = libro.AddWorksheet("Cuotas");
        Encabezado(q, "Fila", "Identificación", "Cuota", "Dividendos", "Retención", "Trasladable", "Neto");
        int fq = 2;
        foreach (var f in calculadas)
            foreach (var cuota in f.Resultado!.Cuotas)
            {
                q.Cell(fq, 1).Value = f.Fila;
                q.Cell(fq, 2).Value = f.Identificacion;
                q.Cell(fq, 3).Value = cuota.Numero;
                int col = 4;
                foreach (var v in new[] { cuota.Dividendos, cuota.Retencion, cuota.Trasladable, cuota.Neto })
                {
                    var cel = q.Cell(fq, col++);
                    cel.Value = (double)v;
                    cel.Style.NumberFormat.Format = FormatoPesos;
                }
                fq++;
            }
        q.Cell(1, 9).Value = AvisoSintetico;
        q.Columns().AdjustToContents();

        // Rechazos
        HojaRechazos(libro, RechazosDe(c));
        return Guardar(libro);
    }

    /// <summary>Rechazos y errores de la corrida, sin nombres ni montos (V-07, V-09).</summary>
    public static IReadOnlyList<RechazoCorrida> RechazosDe(CorridaExportada c) =>
        c.Filas.Where(f => f.Estado is "RECHAZADO_FORMULARIO" or "RECHAZADO_SERVICIO" or "ERROR_TECNICO")
            .OrderBy(f => f.Fila)
            .Select(f => new RechazoCorrida(f.Fila, f.Identificacion,
                f.Estado switch { "RECHAZADO_FORMULARIO" => "FORMULARIO", "RECHAZADO_SERVICIO" => "SERVICIO", _ => "TECNICO" },
                f.Columna, f.Codigo ?? string.Empty, f.Motivo ?? string.Empty))
            .ToList();

    // ---- Utilidades ----
    private static void HojaRechazos(XLWorkbook libro, IReadOnlyList<RechazoCorrida> rechazos)
    {
        var h = libro.AddWorksheet("Rechazos");
        Encabezado(h, "Fila", "Identificación", "Origen", "Columna", "Código", "Motivo");
        int f = 2;
        foreach (var r in rechazos)
        {
            h.Cell(f, 1).Value = r.Fila;
            h.Cell(f, 2).Value = r.Identificacion ?? string.Empty;
            h.Cell(f, 3).Value = r.Origen switch { "FORMULARIO" => "Formulario", "SERVICIO" => "Servicio", _ => "Técnico" };
            h.Cell(f, 4).Value = r.Columna ?? string.Empty;
            h.Cell(f, 5).Value = r.Codigo;
            h.Cell(f, 6).Value = r.Motivo;
            f++;
        }
        h.Cell(1, 8).Value = AvisoSintetico;
        h.Columns().AdjustToContents();
    }

    private static void Encabezado(IXLWorksheet hoja, params string[] titulos)
    {
        for (int i = 0; i < titulos.Length; i++)
        {
            var c = hoja.Cell(1, i + 1);
            c.Value = titulos[i];
            c.Style.Font.Bold = true;
        }
    }

    private static void Llenar(IXLWorksheet hoja, int columna, string[] valores)
    {
        for (int i = 0; i < valores.Length; i++) hoja.Cell(i + 1, columna).Value = valores[i];
    }

    private static byte[] Guardar(Action<XLWorkbook> construir)
    {
        using var libro = new XLWorkbook();
        construir(libro);
        return Guardar(libro);
    }

    private static byte[] Guardar(XLWorkbook libro)
    {
        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        return ms.ToArray();
    }
}

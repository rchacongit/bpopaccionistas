using System.IO.Compression;
using ClosedXML.Excel;
using Retencion.Archivos;

namespace Retencion.Pruebas;

/// <summary>Arma archivos .xlsx de prueba en memoria con la plantilla de la HU-02 (sección 11).</summary>
public static class ArchivosHelper
{
    public static readonly string[] Encabezado = ["identificacion", "nombre", "numero_acciones", "tipo_contribuyente", "concepto_retencion", "trasladable_ya_aplicada"];

    /// <summary>Cada fila: identificacion, nombre, acciones, tipo, concepto, marca (objetos para probar tipos de celda).</summary>
    public static byte[] Libro(IEnumerable<object?[]> filas, string[]? encabezado = null, bool conControl = true, string version = "1", Action<IXLWorksheet>? ajustar = null)
    {
        using var libro = new XLWorkbook();
        var h = libro.AddWorksheet("Accionistas");
        var enc = encabezado ?? Encabezado;
        for (int c = 0; c < enc.Length; c++) h.Cell(1, c + 1).Value = enc[c];
        int f = 2;
        foreach (var fila in filas)
        {
            for (int c = 0; c < fila.Length; c++)
            {
                var celda = h.Cell(f, c + 1);
                switch (fila[c])
                {
                    case null: break;
                    case string t: celda.Value = t; break;
                    case int i: celda.Value = (double)i; break;
                    case long l: celda.Value = (double)l; break;
                    case double d: celda.Value = d; break;
                }
            }
            f++;
        }
        if (conControl)
        {
            var control = libro.AddWorksheet("Control");
            control.Cell(1, 1).Value = "version_plantilla";
            control.Cell(1, 2).Value = version;
        }
        ajustar?.Invoke(h);
        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Archivo de prueba de 8 filas de la HU-02 (sin la columna nombre llena).</summary>
    public static byte[] Prueba8Filas() => Libro(
    [
        ["ID-0001", null, 15_000_000L, "Juridica Domiciliado", "7,5%", "No"],
        ["ID-0002", null, 24_000_000L, "Juridica No Domiciliado", "10%", "No"],
        ["ID-0003", null, 90_000_000L, "Juridica Domiciliado", "Exento por norma", "No"],
        ["ID-0004", null, 36_000_000L, "Juridica Domiciliado", "Grupo Empresarial", "No"],
        ["ID-0005", null, 2_500_000L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
        ["ID-0006", null, 999_900L, "Natural Domiciliado", ">300 UVT - 10%", "No"],
        ["ID-0007", null, 10_000_000L, "Juridica Domiciliado", null, "No"],
        ["ID-0008", null, 5_000_000L, "Natural No Domiciliado", "10%", "No"],
    ]);

    /// <summary>Agrega una entrada vbaProject.bin al zip para simular un libro con macros (LX-01).</summary>
    public static byte[] ConMacros(byte[] xlsx)
    {
        using var ms = new MemoryStream();
        ms.Write(xlsx);
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, leaveOpen: true))
        {
            using var e = zip.CreateEntry("xl/vbaProject.bin").Open();
            e.Write([0xD0, 0xCF, 0x11, 0xE0]);
        }
        return ms.ToArray();
    }

    public static LecturaArchivo Leer(byte[] xlsx, int maximoFilas = 200) => new LectorPlantilla().Leer(new MemoryStream(xlsx), maximoFilas);
}

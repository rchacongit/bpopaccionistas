using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Retencion.Traza;

/// <summary>
/// Adaptador SQLite (archivo local <c>datos/traza.db</c>, variable TRAZA_SQLITE). La traza no es modificable
/// (RNF-06 de la HU-01): disparadores que abortan cualquier UPDATE o DELETE.
/// </summary>
public sealed class RepositorioTrazaSqlite : IRepositorioTraza
{
    private readonly string _cadena;

    public RepositorioTrazaSqlite(string rutaArchivo)
    {
        var directorio = Path.GetDirectoryName(Path.GetFullPath(rutaArchivo));
        if (!string.IsNullOrEmpty(directorio)) Directory.CreateDirectory(directorio);
        _cadena = new SqliteConnectionStringBuilder { DataSource = rutaArchivo, Mode = SqliteOpenMode.ReadWriteCreate }.ToString();
        Inicializar();
    }

    private void Inicializar()
    {
        try
        {
            using var c = new SqliteConnection(_cadena);
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS traza (
                    id_solicitud TEXT PRIMARY KEY,
                    fecha_hora TEXT NOT NULL,
                    id_corrida TEXT,
                    id_distribucion TEXT,
                    version_calculo TEXT NOT NULL,
                    estado TEXT NOT NULL,
                    codigo_rechazo TEXT,
                    identificacion TEXT,
                    parametros_json TEXT,
                    reglas_json TEXT,
                    resultado_json TEXT
                );
                CREATE INDEX IF NOT EXISTS ix_traza_corrida ON traza (id_corrida);
                CREATE TRIGGER IF NOT EXISTS traza_sin_actualizar BEFORE UPDATE ON traza
                    BEGIN SELECT RAISE(ABORT, 'La traza no se modifica'); END;
                CREATE TRIGGER IF NOT EXISTS traza_sin_borrar BEFORE DELETE ON traza
                    BEGIN SELECT RAISE(ABORT, 'La traza no se modifica'); END;
                """;
            cmd.ExecuteNonQuery();
        }
        catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException)
        {
            throw new TrazaNoDisponibleException(e);
        }
    }

    public void Registrar(RegistroTraza r)
    {
        try
        {
            using var c = new SqliteConnection(_cadena);
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = """
                INSERT INTO traza (id_solicitud, fecha_hora, id_corrida, id_distribucion, version_calculo, estado,
                                   codigo_rechazo, identificacion, parametros_json, reglas_json, resultado_json)
                VALUES ($id, $fecha, $corrida, $distribucion, $version, $estado, $codigo, $ident, $parametros, $reglas, $resultado);
                """;
            cmd.Parameters.AddWithValue("$id", r.IdSolicitud.ToString());
            cmd.Parameters.AddWithValue("$fecha", r.FechaHora.ToString("o", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("$corrida", (object?)r.IdCorrida ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$distribucion", (object?)r.IdDistribucion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$version", r.VersionCalculo);
            cmd.Parameters.AddWithValue("$estado", r.Estado);
            cmd.Parameters.AddWithValue("$codigo", (object?)r.CodigoRechazo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$ident", (object?)r.Identificacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$parametros", (object?)r.ParametrosJson ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$reglas", (object?)r.ReglasJson ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$resultado", (object?)r.ResultadoJson ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }
        catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException)
        {
            throw new TrazaNoDisponibleException(e);
        }
    }

    public bool Disponible()
    {
        try
        {
            using var c = new SqliteConnection(_cadena);
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT 1";
            cmd.ExecuteScalar();
            return true;
        }
        catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

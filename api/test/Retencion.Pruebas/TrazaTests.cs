using Microsoft.Data.Sqlite;
using Retencion.Traza;
using Xunit;

namespace Retencion.Pruebas;

public sealed class TrazaTests : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"traza-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var f in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(_ruta) + "*")) File.Delete(f);
    }

    private static RegistroTraza Registro(Guid? id = null) => new(id ?? Guid.NewGuid(), DateTimeOffset.UtcNow, "CORRIDA-1", "DIV-2026-DEMO", "0.2.0",
        "CALCULADO", null, "ID-0001", "{}", "[]", "{}");

    [Fact] // POST-02: queda una traza por solicitud
    public void Registra_la_traza()
    {
        var repo = new RepositorioTrazaSqlite(_ruta);
        var id = Guid.NewGuid();
        repo.Registrar(Registro(id));
        using var c = new SqliteConnection($"Data Source={_ruta}");
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM traza WHERE id_solicitud = $id AND id_corrida = 'CORRIDA-1'";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        Assert.Equal(1L, (long)cmd.ExecuteScalar()!);
        Assert.True(repo.Disponible());
    }

    [Fact] // RNF-06: la traza no se modifica ni se borra
    public void La_traza_no_es_modificable()
    {
        var repo = new RepositorioTrazaSqlite(_ruta);
        repo.Registrar(Registro());
        using var c = new SqliteConnection($"Data Source={_ruta}");
        c.Open();
        using var upd = c.CreateCommand();
        upd.CommandText = "UPDATE traza SET estado = 'X'";
        Assert.Throws<SqliteException>(() => upd.ExecuteNonQuery());
        using var del = c.CreateCommand();
        del.CommandText = "DELETE FROM traza";
        Assert.Throws<SqliteException>(() => del.ExecuteNonQuery());
    }

    [Fact] // AL-14: la misma solicitud dos veces no se duplica; la falla se informa como traza no disponible
    public void Falla_de_la_traza_se_informa()
    {
        var repo = new RepositorioTrazaSqlite(_ruta);
        var id = Guid.NewGuid();
        repo.Registrar(Registro(id));
        Assert.Throws<TrazaNoDisponibleException>(() => repo.Registrar(Registro(id)));
    }
}

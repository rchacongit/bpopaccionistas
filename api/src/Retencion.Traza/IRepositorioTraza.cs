namespace Retencion.Traza;

/// <summary>Una fila de la traza por solicitud (POST-02 de la HU-01). Nunca lleva el nombre del accionista (SG-06).</summary>
public sealed record RegistroTraza(
    Guid IdSolicitud, DateTimeOffset FechaHora, string? IdCorrida, string? IdDistribucion, string VersionCalculo,
    string Estado, string? CodigoRechazo, string? Identificacion, string? ParametrosJson, string? ReglasJson, string? ResultadoJson);

/// <summary>S-05: la traza va detrás de una interfaz; el adaptador Oracle 19c llega con la integración (ADR-08).</summary>
public interface IRepositorioTraza
{
    /// <summary>Guarda el registro; si falla lanza <see cref="TrazaNoDisponibleException"/> (AL-14 de la HU-01).</summary>
    void Registrar(RegistroTraza registro);

    bool Disponible();
}

public sealed class TrazaNoDisponibleException(Exception? interna = null) : Exception("La traza no está disponible", interna);

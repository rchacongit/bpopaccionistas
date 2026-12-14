using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Retencion.Api;
using Retencion.Archivos;
using Retencion.Dominio;
using Retencion.Traza;

var builder = WebApplication.CreateBuilder(args);

var maximoBytes = builder.Configuration.GetValue("Archivos:TamanoMaximoBytes", 5L * 1024 * 1024);
var maximoFilas = builder.Configuration.GetValue("Archivos:MaximoFilas", 200);
const long holguraMultipart = 1024 * 1024;

builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maximoBytes + holguraMultipart);
// El archivo se lee en memoria y no se guarda en disco (LX-02): sin buffers temporales.
builder.Services.Configure<FormOptions>(o =>
{
    o.MemoryBufferThreshold = int.MaxValue;
    o.MultipartBodyLengthLimit = maximoBytes + holguraMultipart;
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRepositorioTraza>(sp =>
    new RepositorioTrazaSqlite(builder.Configuration["TRAZA_SQLITE"] ?? "datos/traza.db"));
builder.Services.AddSingleton<LectorPlantilla>();
builder.Services.AddSingleton<GeneradorArchivos>();

var app = builder.Build();

var opcionesJson = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = false };
const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

IResult Problema(Rechazo r, Guid? idSolicitud = null) =>
    Results.Json(Serializacion.Problema(r, idSolicitud), opcionesJson, "application/problem+json", r.Estado);

// TEC-002: error interno controlado, sin detalles técnicos ni valores parciales (AL-14 de la HU-01).
app.Use(async (contexto, siguiente) =>
{
    try { await siguiente(); }
    catch (BadHttpRequestException e) when (e.StatusCode == StatusCodes.Status413PayloadTooLarge)
    {
        if (!contexto.Response.HasStarted)
            await Problema(new Rechazo("ARC-003", "Archivo demasiado grande", "El archivo supera el tamaño máximo permitido", 413)).ExecuteAsync(contexto);
    }
    catch (Exception e)
    {
        app.Logger.LogError("Error interno controlado ({Tipo})", e.GetType().Name); // sin datos de personas
        if (!contexto.Response.HasStarted)
            await Problema(new Rechazo("TEC-002", "Error interno", "Error interno controlado", 500)).ExecuteAsync(contexto);
    }
});

// ---- HU-01: POST /api/v1/calculos ----
app.MapPost("/api/v1/calculos", async (HttpRequest peticion, IRepositorioTraza traza, TimeProvider reloj, ILogger<Program> log) =>
{
    JsonDocument documento;
    try { documento = await JsonDocument.ParseAsync(peticion.Body); }
    catch (JsonException) { return Problema(new Rechazo("SOL-001", "Solicitud mal formada", "El cuerpo no es JSON válido", 400)); }

    using (documento)
    {
        var idSolicitud = Guid.NewGuid();
        var ahora = reloj.GetLocalNow();
        SolicitudCalculo solicitud;
        try
        {
            solicitud = ValidadorSolicitud.Validar(documento.RootElement, ahora.Year);
        }
        catch (RechazoException e)
        {
            // POST-02: la traza queda también en el rechazo; si falla, el rechazo se devuelve igual.
            try
            {
                traza.Registrar(new RegistroTraza(idSolicitud, ahora, null, null, Catalogos.VersionCalculo, "RECHAZADO", e.Rechazo.Codigo, null, null, null, null));
            }
            catch (TrazaNoDisponibleException) { log.LogWarning("Traza no disponible al registrar el rechazo {IdSolicitud}", idSolicitud); }
            log.LogInformation("Solicitud {IdSolicitud} rechazada con {Codigo}", idSolicitud, e.Rechazo.Codigo);
            return Problema(e.Rechazo, idSolicitud);
        }

        var liquidacion = MotorLiquidacion.Liquidar(solicitud.Distribucion, solicitud.Accionista);
        var respuesta = Serializacion.Resultado(idSolicitud, ahora, solicitud, liquidacion);

        try
        {
            traza.Registrar(new RegistroTraza(idSolicitud, ahora, solicitud.IdCorrida, solicitud.Distribucion.IdDistribucion, Catalogos.VersionCalculo,
                "CALCULADO", null, solicitud.Accionista.Identificacion,
                JsonSerializer.Serialize(respuesta["parametros_usados"], opcionesJson),
                JsonSerializer.Serialize(respuesta["reglas_aplicadas"], opcionesJson),
                JsonSerializer.Serialize(new { anual = respuesta["anual"], cuotas = respuesta["cuotas"], desglose = respuesta["desglose"] }, opcionesJson)));
        }
        catch (TrazaNoDisponibleException)
        {
            // AL-14 / POST-06: sin traza no hay resultado ni valores parciales.
            log.LogError("Traza no disponible; la solicitud {IdSolicitud} no se calculó", idSolicitud);
            return Problema(new Rechazo("TEC-001", "Servicio no disponible", "El servicio no puede dejar la traza; intente de nuevo más tarde", 503, null, "AL-14 de la HU-01"), idSolicitud);
        }

        // CA-17: ni identificaciones ni valores por persona en los logs técnicos.
        log.LogInformation("Cálculo realizado. Solicitud {IdSolicitud}, corrida {IdCorrida}", idSolicitud, solicitud.IdCorrida ?? "-");
        return Results.Json(respuesta, opcionesJson, "application/json", 200);
    }
});

app.MapGet("/api/v1/salud", (IRepositorioTraza traza) =>
    traza.Disponible()
        ? Results.Json(new Dictionary<string, object?> { ["estado"] = "OK", ["version"] = Catalogos.VersionCalculo, ["datos_sinteticos"] = true }, opcionesJson)
        : Problema(new Rechazo("TEC-001", "Servicio no disponible", "El servicio no está disponible", 503)));

// ---- HU-02 y HU-03: archivos ----
app.MapGet("/api/v1/archivos/plantilla", (GeneradorArchivos generador) =>
    Results.File(generador.Plantilla(maximoFilas), Xlsx, "plantilla_accionistas_v1.xlsx"));

app.MapPost("/api/v1/archivos/lecturas", async (HttpRequest peticion, LectorPlantilla lector) =>
{
    if (!peticion.HasFormContentType)
        return Problema(new Rechazo("ARC-001", "Archivo no válido", "Envíe el archivo .xlsx como multipart/form-data en el campo «archivo»"));
    IFormCollection formulario;
    try { formulario = await peticion.ReadFormAsync(); }
    catch (InvalidDataException) { return Problema(new Rechazo("ARC-001", "Archivo no válido", "El archivo no es un .xlsx válido")); }
    var archivo = formulario.Files["archivo"];
    if (archivo is null) return Problema(new Rechazo("ARC-001", "Archivo no válido", "Falta el archivo en el campo «archivo»"));
    if (archivo.Length > maximoBytes)
        return Problema(new Rechazo("ARC-003", "Archivo demasiado grande", $"El archivo supera el tamaño máximo de {maximoBytes / (1024 * 1024)} MB", 413));
    try
    {
        await using var flujo = archivo.OpenReadStream();
        return Results.Json(Serializacion.Lectura(lector.Leer(flujo, maximoFilas)), opcionesJson);
    }
    catch (RechazoException e) { return Problema(e.Rechazo); }
});

async Task<IResult> ConCuerpo(HttpRequest peticion, Func<JsonElement, IResult> accion)
{
    JsonDocument documento;
    try { documento = await JsonDocument.ParseAsync(peticion.Body); }
    catch (JsonException) { return Problema(new Rechazo("SOL-001", "Solicitud mal formada", "El cuerpo no es JSON válido", 400)); }
    using (documento)
    {
        try { return accion(documento.RootElement); }
        catch (RechazoException e) { return Problema(e.Rechazo); }
    }
}

app.MapPost("/api/v1/archivos/errores-carga", (HttpRequest p, GeneradorArchivos g) =>
    ConCuerpo(p, raiz => Results.File(g.ErroresCarga(CuerposArchivos.ErroresCarga(raiz)), Xlsx, "errores_carga.xlsx")));

app.MapPost("/api/v1/archivos/exportaciones", (HttpRequest p, GeneradorArchivos g) =>
    ConCuerpo(p, raiz =>
    {
        var corrida = CuerposArchivos.Corrida(raiz);
        return Results.File(g.Exportacion(corrida), Xlsx, $"resultado_corrida_{corrida.IdCorrida}.xlsx");
    }));

app.MapPost("/api/v1/archivos/rechazos", (HttpRequest p, GeneradorArchivos g) =>
    ConCuerpo(p, raiz =>
    {
        var (idCorrida, rechazos) = CuerposArchivos.Rechazos(raiz);
        return Results.File(g.Rechazos(rechazos), Xlsx, $"rechazos_corrida_{idCorrida}.xlsx");
    }));

app.Run();

public partial class Program;

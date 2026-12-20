using System.Text.Json.Serialization;
using Carter;
using DOTNET_Seguridad.Api.Configuracion;
using DOTNET_Seguridad.Api.Errores;
using DOTNET_Seguridad.Api.Seguridad;
using DOTNET_Seguridad.Aplicacion;
using DOTNET_Seguridad.Autenticacion;
using DOTNET_Seguridad.Persistencia;
using DOTNET_Seguridad.Persistencia.Inicializacion;

var builder = WebApplication.CreateBuilder(args);
var archivoPrivado = File.Exists("/etc/secrets/appsettings.Local.json")
    ? "/etc/secrets/appsettings.Local.json"
    : "appsettings.Local.json";
builder.Configuration.AddJsonFile(archivoPrivado, optional: true, reloadOnChange: false);
builder.Services.AgregarAplicacion();
builder.Services.AgregarPersistencia(builder.Configuration);
builder.Services.AgregarAutenticacion(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();
builder.Services.AgregarSeguridadApi(builder.Configuration);
builder.Services.AddCarter();
builder.Services.ConfigureHttpJsonOptions(opciones =>
    opciones.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);

var app = builder.Build();
app.UsarManejoErrores();
if (!app.Configuration.GetValue<bool>("HttpsEnProxy"))
    app.UseHttpsRedirection();
app.UseCors();
app.UsarDocumentacionApi();
app.UsarSeguridadApi();
app.MapCarter();
app.MapHealthChecks("/salud").AllowAnonymous().ExcludeFromDescription();

if (app.Configuration.GetValue("BaseDatos:Inicializar", true))
    await app.Services.InicializarBaseDatosAsync();

await app.RunAsync();

public partial class Program { }

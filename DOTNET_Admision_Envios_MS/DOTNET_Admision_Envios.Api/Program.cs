using System.Globalization;
using System.Text.Json.Serialization;
using Carter;
using DOTNET_Admision_Envios.Api.Configuracion;
using DOTNET_Admision_Envios.Api.Errores;
using DOTNET_Admision_Envios.Api.Seguridad;
using DOTNET_Admision_Envios.Aplicacion;
using DOTNET_Admision_Envios.Integracion;
using DOTNET_Admision_Envios.Persistencia;
using DOTNET_Admision_Envios.Persistencia.Inicializacion;

var builder = WebApplication.CreateBuilder(args);
var archivoPrivado = File.Exists("/etc/secrets/appsettings.Local.json")
    ? "/etc/secrets/appsettings.Local.json"
    : "appsettings.Local.json";
builder.Configuration.AddJsonFile(archivoPrivado, optional: true, reloadOnChange: false);

CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-CO");
builder.Services.AgregarAplicacion();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();
builder.Services.AgregarSeguridadApi(builder.Configuration);
builder.Services.AgregarPersistencia(builder.Configuration);
builder.Services.AgregarIntegracion(builder.Configuration);
builder.Services.AddCarter();
builder.Services.ConfigureHttpJsonOptions(opciones =>
{
    opciones.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    opciones.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    opciones.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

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

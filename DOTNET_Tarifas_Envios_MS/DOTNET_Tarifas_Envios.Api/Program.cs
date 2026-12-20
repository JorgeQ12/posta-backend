using System.Text.Json.Serialization;
using Carter;
using DOTNET_Tarifas_Envios.Api.Configuracion;
using DOTNET_Tarifas_Envios.Api.Errores;
using DOTNET_Tarifas_Envios.Api.Seguridad;
using DOTNET_Tarifas_Envios.Aplicacion;
using DOTNET_Tarifas_Envios.Persistencia;
using DOTNET_Tarifas_Envios.Persistencia.Inicializacion;

var builder = WebApplication.CreateBuilder(args);
var archivoPrivado = File.Exists("/etc/secrets/appsettings.Local.json")
    ? "/etc/secrets/appsettings.Local.json"
    : "appsettings.Local.json";
builder.Configuration.AddJsonFile(archivoPrivado, optional: true, reloadOnChange: false);
builder.Services.AgregarAplicacion();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();
builder.Services.AgregarSeguridadApi(builder.Configuration);
builder.Services.ConfigureHttpJsonOptions(opciones =>
    opciones.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddCarter();
builder.Services.AgregarPersistencia(builder.Configuration);

var app = builder.Build();
app.UsarManejoErrores();
if (!app.Configuration.GetValue<bool>("HttpsEnProxy"))
    app.UseHttpsRedirection();
app.UseCors(SeguridadApi.OrigenNavegador);
app.UsarDocumentacionApi();
app.UsarSeguridadApi();
app.MapCarter();
app.MapHealthChecks("/salud").AllowAnonymous().ExcludeFromDescription();
app.VerificarAutorizacion();

if (app.Configuration.GetValue("BaseDatos:Inicializar", true))
    await app.Services.InicializarBaseDatosAsync();

app.Run();

public partial class Program { }

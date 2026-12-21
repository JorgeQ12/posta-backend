using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using DOTNET_Tarifas_Envios.Api.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Unitarias;

public sealed class SeguridadApiPruebas
{
    private const string Origen = "https://portal.example";
    private const string Cotizacion = "/api/v1/envios/cotizacion";

    [Theory]
    [InlineData(null)]
    [InlineData("http://portal.example")]
    [InlineData("https://portal.example/ruta")]
    [InlineData("https://usuario@portal.example")]
    public void SoloAceptaOrigenesHttpsSinRutasNiDatosDeUsuario(string? origen)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
        configuracion["OrigenPermitido"] = origen;
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarSeguridadApi(configuracion));
        Assert.Contains("OrigenPermitido", error.Message);
    }

    [Fact]
    public void ExigeLaConfiguracionDeSesionInclusoConOrigenValido()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
        configuracion["OrigenPermitido"] = Origen;
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AgregarSeguridadApi(configuracion));
    }

    [Fact]
    public async Task ElPermisoDeConsultaNoPermiteEditarYElOrigenEsExplicito()
    {
        using var proveedor = CrearServicios();
        var politica = proveedor.GetRequiredService<IOptions<CorsOptions>>().Value.GetPolicy("OrigenNavegador")!;
        Assert.Equal([Origen], politica.Origins);
        Assert.True(politica.SupportsCredentials);
        Assert.Equal(["GET", "POST", "PUT"], politica.Methods);
        var autorizacion = proveedor.GetRequiredService<IAuthorizationService>();
        var operador = new ClaimsPrincipal(new ClaimsIdentity([new Claim("permiso", "tarifas.leer")], "prueba"));

        Assert.True((await autorizacion.AuthorizeAsync(operador, "tarifas.leer")).Succeeded);
        Assert.False((await autorizacion.AuthorizeAsync(operador, "tarifas.editar")).Succeeded);
    }

    [Fact]
    public async Task LaCookieIdentificaLaSesionYElBearerSeReservaALaCotizacionInterna()
    {
        using var proveedor = CrearServicios();
        var esquema = new AuthenticationScheme("Bearer", null, typeof(JwtBearerHandler));
        var opciones = proveedor.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(esquema.Name);
        Assert.Equal("tarifas", opciones.TokenValidationParameters.ValidAudience);
        Assert.Equal("emisor-pruebas", opciones.TokenValidationParameters.ValidIssuer);
        Assert.True(opciones.TokenValidationParameters.ValidateLifetime);

        async Task<MessageReceivedContext> Recibir(string metodo, string ruta, bool cookie)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = metodo;
            http.Request.Path = ruta;
            if (cookie) http.Request.Headers.Cookie = $"{SeguridadApi.CookieSesion}=sesion";
            else http.Request.Headers.Authorization = "Bearer interno";
            var contexto = new MessageReceivedContext(http, esquema, opciones);
            await opciones.Events.MessageReceived(contexto);
            return contexto;
        }

        Assert.Equal("sesion", (await Recibir("GET", "/api/v1/tarifas/vigente", true)).Token);
        Assert.True((await Recibir("GET", Cotizacion, false)).Result!.None);
        Assert.True((await Recibir("POST", "/api/v1/tarifas/vigente", false)).Result!.None);
        Assert.Null((await Recibir("POST", Cotizacion, false)).Result);
    }

    [Fact]
    public async Task LaSesionRequiereUnOperadorConIdentificadorValido()
    {
        using var proveedor = CrearServicios();
        var esquema = new AuthenticationScheme("Bearer", null, typeof(JwtBearerHandler));
        var opciones = proveedor.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(esquema.Name);
        async Task<AuthenticateResult?> Identificar(string? identificador)
        {
            var contexto = new TokenValidatedContext(new DefaultHttpContext(), esquema, opciones)
            {
                Principal = identificador is null ? null :
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", identificador)]))
            };
            await opciones.Events.TokenValidated(contexto);
            return contexto.Result;
        }

        Assert.NotNull((await Identificar(null))?.Failure);
        Assert.NotNull((await Identificar("invalido"))?.Failure);
        Assert.NotNull((await Identificar(Guid.Empty.ToString()))?.Failure);
        Assert.Null(await Identificar(Guid.NewGuid().ToString()));
    }

    [Theory]
    [InlineData("GET", false, false, null, null, 204)]
    [InlineData("GET", true, true, null, null, 400)]
    [InlineData("PUT", true, false, null, "application/json", 403)]
    [InlineData("PUT", true, false, Origen, "text/plain", 415)]
    [InlineData("PUT", true, false, Origen, "application/json", 204)]
    [InlineData("POST", true, false, "https://otro.example", "application/json", 403)]
    [InlineData("POST", false, false, null, "application/json", 403)]
    [InlineData("POST", false, true, null, "application/json", 204)]
    public async Task ElFiltroCompruebaOrigenFormatoYCredencialesAntesDeContinuar(
        string metodo, bool cookie, bool bearer, string? origen, string? formato, int esperado)
    {
        await using var app = CrearAplicacionVacia();
        app.UsarSeguridadApi();
        var procesar = ResponderSinCuerpo(app, 204);
        var http = new DefaultHttpContext { RequestServices = app.Services };
        http.Request.Method = metodo;
        http.Request.Path = metodo == "POST" ? Cotizacion : "/api/v1/tarifas/vigente";
        http.Request.ContentType = formato;
        http.Request.Headers.Origin = origen;
        if (cookie) http.Request.Headers.Cookie = $"{SeguridadApi.CookieSesion}=sesion";
        if (bearer) http.Request.Headers.Authorization = "Bearer interno";

        await procesar(http);

        Assert.Equal(esperado, http.Response.StatusCode);
        if (esperado == 204) Assert.Equal("no-store", http.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task LasRutasDeLaApiDebenEstarProtegidasAunqueElServicioExpongaSalud(
        bool autorizacion, bool anonimo)
    {
        await using var app = CrearAplicacionVacia();
        app.MapGet("/salud", () => Results.Ok()).AllowAnonymous();
        var ruta = app.MapGet("/api/v1/tarifas/vigente", () => Results.Ok());
        if (autorizacion) ruta.RequireAuthorization("tarifas.leer");
        if (anonimo) ruta.AllowAnonymous();

        if (autorizacion && !anonimo)
            app.VerificarAutorizacion();
        else
            Assert.Throws<InvalidOperationException>(() => app.VerificarAutorizacion());
    }

    [Theory]
    [InlineData(401, "Inicia sesión para continuar.")]
    [InlineData(403, "Acceso denegado.")]
    [InlineData(404, "No se encontró el recurso.")]
    [InlineData(415, "Se requiere application/json.")]
    [InlineData(405, "No se pudo procesar la solicitud.")]
    public async Task LosRechazosSinCuerpoMantienenElEstadoYExplicanElMotivo(int estado, string detalle)
    {
        await using var app = CrearAplicacionVacia();
        // La extensión pública pertenece a un tipo interno del proyecto web.
        var extension = typeof(SeguridadApi).Assembly.GetType("DOTNET_Tarifas_Envios.Api.Errores.ManejoErrores", true)!
            .GetMethod("UsarManejoErrores")!.CreateDelegate<Action<WebApplication>>();
        extension(app);
        var procesar = ResponderSinCuerpo(app, estado);
        var http = new DefaultHttpContext { RequestServices = app.Services };
        using var cuerpo = new MemoryStream();
        http.Response.Body = cuerpo;

        await procesar(http);

        Assert.Equal(estado, http.Response.StatusCode);
        using var problema = JsonDocument.Parse(cuerpo.ToArray());
        Assert.Equal(detalle, problema.RootElement.GetProperty("detail").GetString());
    }

    private static RequestDelegate ResponderSinCuerpo(IApplicationBuilder filtros, int estado)
    {
        filtros.Run(contexto =>
        {
            contexto.Response.StatusCode = estado;
            return Task.CompletedTask;
        });
        return filtros.Build();
    }

    // Solo se construye el delegado de filtros, sin iniciar un servidor ni abrir puertos.
    private static WebApplication CrearAplicacionVacia()
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.Services.AddSingleton(Mock.Of<IServer>(s => s.Features == new FeatureCollection()));
        builder.Configuration["OrigenPermitido"] = Origen;
        builder.Services.AddRouting();
        builder.Services.AddProblemDetails();
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
        return builder.Build();
    }

    private static ServiceProvider CrearServicios()
    {
        var archivo = Path.GetTempFileName();
        try
        {
            using var clave = RSA.Create(2048);
            File.WriteAllText(archivo, clave.ExportSubjectPublicKeyInfoPem());
            var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
            configuracion["OrigenPermitido"] = Origen;
            configuracion["Jwt:Emisor"] = "emisor-pruebas";
            configuracion["Jwt:ClavePublica"] = archivo;
            var servicios = new ServiceCollection().AddLogging();
            servicios.AgregarSeguridadApi(configuracion);
            return servicios.BuildServiceProvider();
        }
        finally
        {
            File.Delete(archivo);
        }
    }
}

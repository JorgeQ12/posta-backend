using System.Security.Claims;
using System.Text.Json;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Api;

public class MiddlewarePruebas
{
    private const string Origen = "https://posta.example";

    [Theory]
    [InlineData("GET", null, null, 204)]
    [InlineData("POST", null, "application/json", 403)]
    [InlineData("POST", "https://otro.example", "application/json", 403)]
    [InlineData("POST", Origen, "text/plain", 415)]
    [InlineData("POST", Origen, "application/json; charset=utf-8", 204)]
    public async Task ElRegistroExigeOrigenExactoYCuerpoJson(string metodo, string? origen, string? tipo, int estado)
    {
        var builder = CrearContenedor();
        builder.Configuration["OrigenPermitido"] = Origen;
        builder.Services.AddRouting();
        ConfiguracionApi.Seguridad(builder.Services, builder.Configuration);
        var autenticacion = new Mock<IAuthenticationService>();
        var usuario = new ClaimsPrincipal(new ClaimsIdentity("prueba"));
        autenticacion.Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string?>()))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(usuario, "prueba")));
        builder.Services.AddSingleton(autenticacion.Object);
        await using var app = builder.Build();
        ConfiguracionApi.UsarSeguridad(app);
        var contexto = Contexto(app);
        contexto.Request.Method = metodo;
        contexto.Request.Headers.Origin = origen;
        contexto.Request.ContentType = tipo;
        await Invocar(app, contexto, 204);
        Assert.Equal(estado, contexto.Response.StatusCode);
        if (estado == 204) Assert.Equal("no-store", contexto.Response.Headers.CacheControl.ToString());
    }

    [Theory]
    [InlineData(401, "Inicia sesión para continuar.")]
    [InlineData(403, "Acceso denegado.")]
    [InlineData(404, "No se encontró el recurso.")]
    [InlineData(415, "Se requiere application/json.")]
    [InlineData(429, "No se pudo procesar la solicitud.")]
    public async Task CompletaLasRespuestasDeErrorVaciasConElMensajeCorrespondiente(int estado, string mensaje)
    {
        var builder = CrearContenedor();
        builder.Services.AddProblemDetails();
        await using var app = builder.Build();
        ConfiguracionApi.UsarErrores(app);
        var contexto = Contexto(app);
        await Invocar(app, contexto, estado);
        Assert.Equal(estado, contexto.Response.StatusCode);
        Assert.Equal(mensaje, Detalle(contexto));
    }

    [Theory]
    [InlineData(413, "Revisa el formato de la solicitud.")]
    [InlineData(500, "No se pudo completar la operación.")]
    public async Task ElManejadorConservaElEstadoSinExponerLaExcepcion(int estado, string mensaje)
    {
        var tipo = typeof(EnvioEndpoints).Assembly.GetTypes().Single(typeof(IExceptionHandler).IsAssignableFrom);
        using var servicios = new ServiceCollection().AddLogging().AddSingleton(typeof(IExceptionHandler), tipo)
            .BuildServiceProvider();
        var contexto = new DefaultHttpContext { RequestServices = servicios };
        contexto.Response.Body = new MemoryStream();
        Exception error = estado == 500 ? new InvalidOperationException("detalle interno")
            : new BadHttpRequestException("detalle interno", 413);
        Assert.True(await servicios.GetRequiredService<IExceptionHandler>().TryHandleAsync(contexto, error, default));
        Assert.Equal(estado, contexto.Response.StatusCode);
        Assert.Equal(mensaje, Detalle(contexto));
    }

    private static WebApplicationBuilder CrearContenedor()
    {
        var builder = WebApplication.CreateEmptyBuilder(new());
        builder.Services.AddSingleton(Mock.Of<IServer>(s => s.Features == new FeatureCollection()));
        return builder;
    }

    private static DefaultHttpContext Contexto(WebApplication app) =>
        new() { RequestServices = app.Services, Response = { Body = new MemoryStream() } };

    private static string? Detalle(HttpContext contexto) =>
        JsonSerializer.Deserialize<JsonElement>(((MemoryStream)contexto.Response.Body).ToArray())
            .GetProperty("detail").GetString();

    // Solo se construye e invoca el delegado de middleware. No se inicia el host.
    private static Task Invocar(IApplicationBuilder cadena, HttpContext contexto, int estado)
    {
        cadena.Run(http =>
        {
            http.Response.StatusCode = estado;
            return Task.CompletedTask;
        });
        return cadena.Build()(contexto);
    }
}

using System.Text.Json;
using DOTNET_Seguridad.Api.Seguridad;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class ProteccionHttp
{
    private const string Origen = "https://portal.example";

    [Theory]
    [InlineData("GET", null, null, null, 204)]
    [InlineData("DELETE", Origen, null, null, 403)]
    [InlineData("DELETE", Origen, Origen, null, 204)]
    [InlineData("POST", null, Origen, "application/json", 403)]
    [InlineData("POST", Origen, "https://otro.example", "application/json", 403)]
    [InlineData("POST", Origen, Origen, "text/plain", 415)]
    [InlineData("POST", Origen, Origen, "application/json; charset=utf-8", 204)]
    public async Task VerificaOrigenYFormatoAntesDeContinuar(
        string metodo, string? permitido, string? origen, string? contenido, int estado)
    {
        var opciones = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        opciones.Configuration["OrigenPermitido"] = permitido;
        var servidor = new Mock<IServer>(MockBehavior.Strict);
        servidor.SetupGet(s => s.Features).Returns(new FeatureCollection());
        opciones.Services.AddSingleton(servidor.Object);
        opciones.Services.AddRouting();
        opciones.Services.AddAuthentication();
        opciones.Services.AddAuthorization();
        await using var app = opciones.Build();
        app.UsarSeguridadApi();

        // Construye solo la cadena de delegados. La última función identifica si se permitió continuar.
        IApplicationBuilder cadena = app;
        cadena.Use(_ => contexto =>
        {
            contexto.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        });
        var ejecutar = cadena.Build();
        var http = new DefaultHttpContext { RequestServices = app.Services };
        http.Request.Method = metodo;
        http.Request.Headers.Origin = origen;
        http.Request.ContentType = contenido;
        http.Response.Body = new MemoryStream();

        await ejecutar(http);

        Assert.Equal(estado, http.Response.StatusCode);
        if (estado == 204)
            Assert.Equal("no-store", http.Response.Headers.CacheControl);
        else
            Assert.StartsWith("application/problem+json", http.Response.ContentType);
    }

    [Theory]
    [InlineData(400, "Revisa el formato de la solicitud.")]
    [InlineData(500, "No se pudo completar la operación.")]
    public async Task DevuelveUnProblemaSinExponerInformacionInterna(int estado, string detalle)
    {
        var tipo = typeof(SeguridadApi).Assembly.DefinedTypes.Single(t => t.IsAssignableTo(typeof(IExceptionHandler)));
        using var servicios = new ServiceCollection().AddLogging()
            .AddSingleton(typeof(IExceptionHandler), tipo).BuildServiceProvider();
        var manejador = servicios.GetRequiredService<IExceptionHandler>();
        var contexto = new DefaultHttpContext { RequestServices = servicios };
        contexto.Response.Body = new MemoryStream();
        const string interno = "Detalle interno de prueba";
        Exception excepcion = estado == 400 ? new BadHttpRequestException(interno) : new InvalidOperationException(interno);

        var manejada = await manejador.TryHandleAsync(contexto, excepcion, default);

        Assert.True(manejada);
        Assert.Equal(estado, contexto.Response.StatusCode);
        contexto.Response.Body.Position = 0;
        using var respuesta = await JsonDocument.ParseAsync(contexto.Response.Body);
        Assert.Equal(detalle, respuesta.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain(interno, respuesta.RootElement.GetRawText());
    }
}

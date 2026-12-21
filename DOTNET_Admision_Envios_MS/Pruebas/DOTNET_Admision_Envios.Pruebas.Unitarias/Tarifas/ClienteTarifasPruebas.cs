using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using DOTNET_Admision_Envios.Integracion;
using DOTNET_Admision_Envios.Integracion.Tarifas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Tarifas;

public class ClienteTarifasPruebas
{
    private static readonly DatosPaquete Paquete = new(2, 1, 1, 1, 1000);
    private static readonly Uri Url = new("https://tarifas.example/");

    [Theory]
    [InlineData(200, "null", TipoError.NoDisponible)]
    [InlineData(200, "{}", TipoError.NoDisponible)]
    [InlineData(200, "{", TipoError.NoDisponible)]
    [InlineData(400, "null", TipoError.Validacion)]
    [InlineData(422, "null", TipoError.ReglaDeNegocio)]
    [InlineData(401, "", TipoError.NoAutorizado)]
    [InlineData(403, "", TipoError.Prohibido)]
    [InlineData(503, "", TipoError.NoDisponible)]
    public async Task TraduceLosErroresYSoloAdmiteCotizacionesCompletas(int estado, string cuerpo, TipoError tipo)
    {
        using var http = Cliente((_, _) => Task.FromResult(new HttpResponseMessage((HttpStatusCode)estado)
            { Content = new StringContent(cuerpo) }));
        var respuesta = await new ClienteTarifas(http, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(tipo, respuesta.Error!.Tipo);
        Assert.NotEmpty(respuesta.Error.Detalle);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(422)]
    public async Task ConservaElMotivoDelRechazoDelPaquete(int estado)
    {
        using var http = Cliente((_, _) => Task.FromResult(new HttpResponseMessage((HttpStatusCode)estado)
            { Content = JsonContent.Create(new { detail = "Volumen excedido" }) }));
        var respuesta = await new ClienteTarifas(http, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal("Volumen excedido", respuesta.Error!.Detalle);
    }

    [Fact]
    public async Task DistingueUnaCancelacionDelOperadorDeUnFalloDeTransporte()
    {
        foreach (var error in new Exception[] { new TaskCanceledException(), new HttpRequestException(), new IOException() })
        {
            using var http = Cliente((_, _) => throw error);
            var resultado = await new ClienteTarifas(http, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
            Assert.Equal(TipoError.NoDisponible, resultado.Error!.Tipo);
        }
        using var fin = new CancellationTokenSource();
        using var cliente = Cliente((_, ct) =>
        {
            fin.Cancel();
            return Task.FromCanceled<HttpResponseMessage>(ct);
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, fin.Token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("operador-de-prueba")]
    public async Task SoloEnviaElPaqueteConUnaSesionAutenticadaYUnToken(string? token)
    {
        var cotizacion = new Cotizacion(1, 100, 2, 10, 1, 100, 0, 0, 100, 0.19m, 19, 119);
        var solicitudes = 0;
        var transporte = new Transporte(async (solicitud, ct) =>
        {
            solicitudes++;
            Assert.Equal(HttpMethod.Post, solicitud.Method);
            Assert.Equal(new Uri(Url, "/api/v1/envios/cotizacion"), solicitud.RequestUri);
            Assert.Equal("Bearer " + token, solicitud.Headers.Authorization?.ToString());
            Assert.Equal(Paquete, await solicitud.Content!.ReadFromJsonAsync<DatosPaquete>(ct));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(cotizacion) };
        });
        var servicios = Configurar(Url.ToString(), "32");
        servicios.PostConfigureAll<HttpClientFactoryOptions>(o =>
            o.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = transporte));
        var usuario = new ClaimsPrincipal(new ClaimsIdentity(token is null ? null : "prueba"));
        var propiedades = new AuthenticationProperties();
        propiedades.StoreTokens([new AuthenticationToken { Name = "access_token", Value = token ?? "" }]);
        var autenticacion = new Mock<IAuthenticationService>();
        autenticacion.Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), null))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(usuario, propiedades, "prueba")));
        servicios.AddSingleton(autenticacion.Object);
        var contexto = new DefaultHttpContext { User = usuario };
        servicios.AddSingleton(Mock.Of<IHttpContextAccessor>(a => a.HttpContext == contexto));
        using var proveedor = servicios.BuildServiceProvider();
        contexto.RequestServices = proveedor;
        var resultado = await proveedor.GetRequiredService<IServicioTarifas>().CotizarAsync(Paquete, default);
        if (string.IsNullOrEmpty(token))
        {
            Assert.Equal(TipoError.NoAutorizado, resultado.Error!.Tipo);
            Assert.Equal(0, solicitudes);
        }
        else
        {
            Assert.Equal(cotizacion, resultado.Valor);
            Assert.Equal(1, solicitudes);
        }
    }

    [Theory]
    [InlineData("http://tarifas.example", "1")]
    [InlineData("https://tarifas.example", "0")]
    public void RechazaUnaDireccionInseguraOLimitesInvalidos(string url, string conexiones)
    {
        using var servicios = Configurar(url, conexiones).BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => servicios.GetRequiredService<IServicioTarifas>());
    }

    private static ServiceCollection Configurar(string url, string conexiones)
    {
        var servicios = new ServiceCollection();
        servicios.AgregarIntegracion(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Tarifas:Url"] = url, ["Tarifas:ConexionesMaximas"] = conexiones }).Build());
        return servicios;
    }

    private static HttpClient Cliente(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> enviar) =>
        new(new Transporte(enviar)) { BaseAddress = Url };

    private sealed class Transporte(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> enviar)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            enviar(request, ct);
    }
}

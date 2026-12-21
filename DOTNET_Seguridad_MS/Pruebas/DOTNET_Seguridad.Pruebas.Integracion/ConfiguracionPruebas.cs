using DOTNET_Seguridad.Api.Seguridad;
using DOTNET_Seguridad.Autenticacion;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Integracion;

public sealed class ConfiguracionPruebas
{
    [Theory]
    [InlineData("")]
    [InlineData("http://localhost:4200")]
    [InlineData("https://localhost:4200/ingreso")]
    public void SoloSeAceptaUnOrigenHttpsSinRuta(string origen)
    {
        var configuracion = new ConfigurationManager { ["OrigenPermitido"] = origen };
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarSeguridadApi(configuracion));
        Assert.Contains("OrigenPermitido", error.Message);
    }

    [Fact]
    public void ImpideIniciarSinConfiguracionDeFirma()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarAutenticacion(new ConfigurationManager()));
        Assert.Contains("Jwt:ClavePrivada", error.Message);
    }

    [Theory]
    [InlineData("Jwt:ClavePrivada", "")]
    [InlineData("Jwt:ClavePublica", "")]
    [InlineData("Jwt:Emisor", " ")]
    [InlineData("Jwt:DuracionMinutos", "0")]
    public void ElArranqueDetectaConfiguracionesDeSesionIncompletas(string campo, string valor)
    {
        using var api = new ApiSeguridad();
        using var instancia = api.WithWebHostBuilder(builder => builder.UseSetting(campo, valor));

        var error = Assert.Throws<InvalidOperationException>(() => instancia.CreateClient());

        Assert.Contains(campo, error.Message);
    }

    [Fact]
    public async Task ElOrigenDelArchivoPrivadoAutorizaElPreflightConCredenciales()
    {
        var archivo = Path.GetTempFileName();
        const string origen = "https://demo.example";
        try
        {
            await File.WriteAllTextAsync(archivo, """{"OrigenPermitido":"https://demo.example"}""");
            using var api = new ApiSeguridad();
            using var instancia = api.WithWebHostBuilder(builder => builder.UseSetting("ArchivoPrivado", archivo));
            using var cliente = instancia.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(origen) });
            using var solicitud = new HttpRequestMessage(HttpMethod.Options, "/api/v1/sesion");
            solicitud.Headers.Add("Origin", origen);
            solicitud.Headers.Add("Access-Control-Request-Method", "POST");
            solicitud.Headers.Add("Access-Control-Request-Headers", "content-type");

            using var respuesta = await cliente.SendAsync(solicitud);

            Assert.Equal(origen, Assert.Single(respuesta.Headers.GetValues("Access-Control-Allow-Origin")));
            Assert.Equal("true", Assert.Single(respuesta.Headers.GetValues("Access-Control-Allow-Credentials")));
        }
        finally
        {
            File.Delete(archivo);
        }
    }
}

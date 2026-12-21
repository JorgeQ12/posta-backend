using DOTNET_Tarifas_Envios.Api.Seguridad;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Integracion;

public class ConfiguracionTarifasPruebas
{
    [Theory]
    [InlineData("")]
    [InlineData("http://localhost:4200")]
    [InlineData("https://localhost:4200/tarifas")]
    [InlineData("https://usuario@localhost:4200")]
    public void SoloAceptaUnOrigenSeguroSinRutaNiUsuario(string origen)
    {
        var configuracion = new ConfigurationManager { ["OrigenPermitido"] = origen };
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarSeguridadApi(configuracion));
        Assert.Contains("OrigenPermitido", error.Message);
    }

    [Fact]
    public void SinConfiguracionJwtNoSePublicanLasTarifas()
    {
        var configuracion = new ConfigurationManager { ["OrigenPermitido"] = ServidorTarifas.Origen };
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarSeguridadApi(configuracion));
        Assert.Contains("clave pública", error.Message);
    }

    [Theory]
    [InlineData("Jwt:ClavePublica")]
    [InlineData("Jwt:Emisor")]
    public void RechazaLasOpcionesDeValidacionVacias(string opcion)
    {
        using var servidor = new ServidorTarifas();
        using var instancia = servidor.WithWebHostBuilder(builder => builder.UseSetting(opcion, " "));
        var error = Assert.Throws<InvalidOperationException>(() => instancia.CreateClient());
        Assert.Contains("clave pública", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ElArranqueImpidePublicarUnaRutaDeApiSinAutorizacion(bool anonima)
    {
        await using var app = WebApplication.CreateSlimBuilder().Build();
        const string ruta = "/api/v1/tarifas/vigente";
        var endpoint = app.MapGet(ruta, () => "Tarifa");
        if (anonima) endpoint.RequireAuthorization().AllowAnonymous();

        var error = Assert.Throws<InvalidOperationException>(app.VerificarAutorizacion);

        Assert.Contains(ruta, error.Message);
    }
}

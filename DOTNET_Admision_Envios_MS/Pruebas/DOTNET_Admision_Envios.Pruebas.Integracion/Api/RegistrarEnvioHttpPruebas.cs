using System.Net;
using System.Net.Http.Json;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class RegistrarEnvioHttpPruebas(ServidorAdmision api) : IClassFixture<ServidorAdmision>
{
    [Theory]
    [InlineData("/api/v1/envios/1", "numeroGuia")]
    [InlineData("/api/v1/reportes/ventas?pagina=0", "pagina")]
    [InlineData("/api/v1/reportes/ventas?tamano=0", "tamano")]
    public async Task LaValidacionDeUnaConsultaIndicaElCampoIncorrecto(string ruta, string campo)
    {
        using var cliente = api.ConSesion("Consulta", ["envios.leer", "ventas.leer", "tarifas.leer"]);
        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains(campo, await respuesta.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("idUsuario")]
    [InlineData("sinTotalAceptado")]
    [InlineData("negativo")]
    public async Task RechazaUnaVentaInvalidaAntesDeConsultarServicios(string caso)
    {
        using var cliente = api.ConSesion("Operador", ["envios.registrar"]);
        cliente.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
        var cuerpo = ServidorAdmision.SolicitudValida();
        if (caso == "idUsuario") cuerpo["idUsuario"] = Guid.NewGuid();
        else if (caso == "negativo") cuerpo["totalAceptado"] = -1;
        else cuerpo.Remove("totalAceptado");

        using var respuesta = await cliente.PostAsJsonAsync("/api/v1/envios", cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        if (caso == "negativo")
            Assert.Contains("totalAceptado", await respuesta.Content.ReadAsStringAsync());
    }

}

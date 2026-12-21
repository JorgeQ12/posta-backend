using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class RegistrarEnvioHttpPruebas(ServidorAdmision api) : IClassFixture<ServidorAdmision>
{
    [Theory]
    [InlineData("/api/v1/envios/1", "numeroGuia")]
    [InlineData("/api/v1/envios/01000001", "numeroGuia")]
    [InlineData("/api/v1/envios/100000X", "numeroGuia")]
    [InlineData("/api/v1/envios/9223372036854775808", "numeroGuia")]
    [InlineData("/api/v1/reportes/ventas?prefijoGuia=10", "prefijoGuia")]
    [InlineData("/api/v1/reportes/ventas?prefijoGuia=000", "prefijoGuia")]
    [InlineData("/api/v1/reportes/ventas?prefijoGuia=9223372036854775808", "prefijoGuia")]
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
    [InlineData("1000001")]
    [InlineData("9007199254740993")]
    [InlineData("9223372036854775807")]
    public async Task LaConsultaDevuelveLaGuiaComoTextoSinPerderDigitos(string numero)
    {
        using var cliente = api.ConSesion("Consulta", ["envios.leer"]);
        var envio = await cliente.GetFromJsonAsync<JsonElement>($"/api/v1/envios/{numero}");

        Assert.Equal(numero, envio.GetProperty("numeroGuia").GetString());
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

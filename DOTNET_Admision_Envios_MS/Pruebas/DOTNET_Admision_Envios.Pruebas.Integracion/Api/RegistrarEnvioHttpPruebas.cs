using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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
    [InlineData(1000000L, "1000001")]
    [InlineData(9007199254740992L, "9007199254740993")]
    [InlineData(long.MaxValue - 1, "9223372036854775807")]
    public async Task ElRegistroYLaConsultaConservanLaGuiaComoTexto(long anterior, string numero)
    {
        await using var alcance = api.Services.CreateAsyncScope();
        var bd = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
        var contador = await bd.Set<Consecutivo>().SingleAsync();
        bd.Entry(contador).Property(c => c.UltimoNumero).CurrentValue = anterior;
        await bd.SaveChangesAsync();

        using var cliente = api.ConSesion("Operador", ["envios.leer", "envios.registrar", "tarifas.leer"]);
        cliente.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
        using var registro = await cliente.PostAsJsonAsync("/api/v1/envios", ServidorAdmision.SolicitudValida());
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);
        Assert.Equal($"/api/v1/envios/{numero}", registro.Headers.Location?.OriginalString);
        var venta = await registro.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(numero, venta.GetProperty("numeroGuia").GetString());

        var envio = await cliente.GetFromJsonAsync<JsonElement>($"/api/v1/envios/{numero}");

        Assert.Equal(numero, envio.GetProperty("numeroGuia").GetString());
        Assert.Equal(ServidorAdmision.Operador, (await bd.Guias.SingleAsync(g => g.NumeroGuia == numero)).IdUsuario);
    }

    [Theory]
    [InlineData("peso")]
    [InlineData("largo")]
    [InlineData("ancho")]
    [InlineData("alto")]
    [InlineData("valorDeclarado")]
    public async Task RechazaNumerosEntreComillasEnElPaquete(string campo)
    {
        using var cliente = api.ConSesion("Operador", ["envios.registrar", "tarifas.leer"]);
        cliente.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
        var datos = JsonSerializer.SerializeToNode(ServidorAdmision.SolicitudValida())!;
        var paquete = datos["paquete"]!;
        paquete[campo] = paquete[campo]!.ToJsonString();

        using var respuesta = await cliente.PostAsJsonAsync("/api/v1/envios", datos);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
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

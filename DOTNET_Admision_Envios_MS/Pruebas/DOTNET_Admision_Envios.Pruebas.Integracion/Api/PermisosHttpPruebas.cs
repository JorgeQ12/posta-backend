using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class PermisosHttpPruebas(ServidorAdmision api) : IClassFixture<ServidorAdmision>
{
    private const string Ciudades = "/api/v1/ciudades";
    private const string Clientes = "/api/v1/clientes?tipoDocumento=CC&documento=123";
    private const string Envios = "/api/v1/envios";
    private const string Guia = Envios + "/1000001";
    private const string Ventas = "/api/v1/reportes/ventas";
    private static readonly string[] Lectura = ["envios.leer", "ventas.leer", "tarifas.leer"];

    [Theory]
    [InlineData(Ciudades)]
    [InlineData(Clientes)]
    [InlineData(Guia)]
    [InlineData(Ventas)]
    [InlineData(Envios)]
    public async Task SinSesionResponde401(string ruta)
    {
        using var cliente = api.CreateClient();
        using var respuesta = await Solicitar(cliente, ruta);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task AmbosRolesConsultanPeroSoloElOperadorPuedeRegistrarYBuscarClientes()
    {
        using var consulta = api.ConSesion("Consulta", Lectura);
        using var operador = api.ConSesion("Operador", [.. Lectura, "envios.registrar"]);
        using var rechazo = await Solicitar(consulta, Envios);
        Assert.Equal(HttpStatusCode.Forbidden, rechazo.StatusCode);

        using var registro = await Solicitar(operador, Envios);
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);
        Assert.Equal(Guia, registro.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Forbidden, (await consulta.GetAsync(Clientes)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await operador.GetAsync(Clientes)).StatusCode);

        foreach (var ruta in new[] { Ciudades, Guia, Ventas })
        {
            Assert.Equal(HttpStatusCode.OK, (await consulta.GetAsync(ruta)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await operador.GetAsync(ruta)).StatusCode);
        }
    }

    [Theory]
    [InlineData(Ciudades, "ventas.leer")]
    [InlineData(Clientes, "envios.leer")]
    [InlineData(Guia, "ventas.leer")]
    [InlineData(Ventas, "envios.leer")]
    [InlineData(Envios, "envios.leer")]
    public async Task ElRolNoReemplazaElPermisoDeLaOperacion(string ruta, string otroPermiso)
    {
        using var cliente = api.ConSesion("Operador", [otroPermiso]);
        using var respuesta = await Solicitar(cliente, ruta);
        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("identificador-invalido")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task ElRegistroRequiereUnOperadorIdentificable(string sujeto)
    {
        using var cliente = api.ConSesion("Operador", ["envios.registrar"], sujeto);
        using var respuesta = await Solicitar(cliente, Envios);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task ElPermisoDeRegistroNoOmiteLaVerificacionDeOrigen()
    {
        using var cliente = api.ConSesion("Operador", ["envios.registrar"]);
        using var respuesta = await cliente.PostAsJsonAsync(Envios, ServidorAdmision.SolicitudValida());
        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task UnOrigenValidoNoPermiteRegistrarContenidoDeTextoPlano()
    {
        using var cliente = api.ConSesion("Operador", ["envios.registrar"]);
        cliente.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
        using var respuesta = await cliente.PostAsync(Envios, new StringContent("texto"));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, respuesta.StatusCode);
    }

    [Fact]
    public async Task LaDocumentacionNoEstaDisponibleEnProduccionNiConSesion()
    {
        using var desarrollo = api.ConSesion("Consulta", Lectura);
        Assert.Equal(HttpStatusCode.OK, (await desarrollo.GetAsync("/openapi.yaml")).StatusCode);
        await using var instancia = api.WithWebHostBuilder(host => host.UseEnvironment("Production"));
        using var produccion = instancia.CreateClient();
        produccion.DefaultRequestHeaders.Add("Cookie", desarrollo.DefaultRequestHeaders.GetValues("Cookie"));
        foreach (var ruta in new[] { "/openapi.yaml", "/swagger/index.html" })
        {
            using var respuesta = await produccion.GetAsync(ruta);
            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
            Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        }
    }

    [Theory]
    [InlineData(ServidorAdmision.Origen, true)]
    [InlineData("https://otro.example", false)]
    public async Task SoloElOrigenConfiguradoPuedeRegistrarDesdeElNavegador(string origen, bool permitido)
    {
        using var cliente = api.CreateClient();
        using var solicitud = new HttpRequestMessage(HttpMethod.Options, Envios);
        solicitud.Headers.Add("Origin", origen);
        solicitud.Headers.Add("Access-Control-Request-Method", "POST");
        solicitud.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal(permitido, respuesta.Headers.Contains("Access-Control-Allow-Origin"));
        if (permitido)
        {
            Assert.Equal(origen, Assert.Single(respuesta.Headers.GetValues("Access-Control-Allow-Origin")));
            Assert.Equal("true", Assert.Single(respuesta.Headers.GetValues("Access-Control-Allow-Credentials")));
        }
    }

    [Theory]
    [InlineData(Envios)]
    [InlineData(Guia)]
    [InlineData(Ventas)]
    public async Task UnJwtVencidoResponde401AunqueElOperadorTengaTodosLosPermisos(string ruta)
    {
        using var cliente = api.ConSesion("Operador", [.. Lectura, "envios.registrar"],
            vencimientoUtc: DateTime.UtcNow.AddMinutes(-10));
        using var respuesta = await Solicitar(cliente, ruta);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    private static Task<HttpResponseMessage> Solicitar(HttpClient cliente, string ruta)
    {
        if (ruta != Envios)
            return cliente.GetAsync(ruta);

        cliente.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
        return cliente.PostAsJsonAsync(ruta, ServidorAdmision.SolicitudValida());
    }
}

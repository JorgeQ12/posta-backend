using System.Net;
using System.Net.Http.Json;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class PermisosHttpPruebas(ServidorAdmision api) : IClassFixture<ServidorAdmision>
{
    private const string Ciudades = "/api/v1/ciudades";
    private const string Envios = "/api/v1/envios";
    private const string Guia = Envios + "/1000001";
    private const string Ventas = "/api/v1/reportes/ventas";
    private static readonly string[] Lectura = ["envios.leer", "ventas.leer", "tarifas.leer"];

    [Theory]
    [InlineData(Ciudades)]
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

    [Theory]
    [InlineData("Consulta", HttpStatusCode.Forbidden)]
    [InlineData("Operador", HttpStatusCode.Created)]
    public async Task AmbosRolesConsultanPeroSoloElOperadorPuedeRegistrar(string rol, HttpStatusCode alRegistrar)
    {
        string[] permisos = rol == "Consulta" ? Lectura : [.. Lectura, "envios.registrar"];
        using var cliente = api.ConSesion(rol, permisos);
        foreach (var ruta in new[] { Ciudades, Guia, Ventas })
        {
            using var consulta = await Solicitar(cliente, ruta);
            Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        }

        using var registro = await Solicitar(cliente, Envios);
        Assert.Equal(alRegistrar, registro.StatusCode);
        if (alRegistrar == HttpStatusCode.Created)
            Assert.Equal(Guia, registro.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData(Ciudades, "ventas.leer")]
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

    private static Task<HttpResponseMessage> Solicitar(HttpClient cliente, string ruta)
    {
        if (ruta != Envios)
            return cliente.GetAsync(ruta);

        cliente.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
        return cliente.PostAsJsonAsync(ruta, ServidorAdmision.SolicitudValida());
    }
}

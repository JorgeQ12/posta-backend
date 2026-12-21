using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using DOTNET_Admision_Envios.Persistencia.Inicializacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class FlujoAdmisionPruebas : IAsyncLifetime
{
    private const string Envios = "/api/v1/envios";
    private const string Ventas = "/api/v1/reportes/ventas";
    private const string Clientes = "/api/v1/clientes";
    private readonly ServidorAdmision api = new();
    private HttpClient operador = null!;

    public async Task InitializeAsync()
    {
        await api.InitializeAsync();
        operador = api.ConSesion("Operador", ["envios.leer", "envios.registrar", "ventas.leer", "tarifas.leer"]);
        operador.DefaultRequestHeaders.Add("Origin", ServidorAdmision.Origen);
    }

    public async Task DisposeAsync()
    {
        operador.Dispose();
        await api.DisposeAsync();
    }

    [Fact]
    public async Task ElClienteUsaLaUltimaDireccionPeroLaGuiaConservaSuHistorial()
    {
        var datos = ServidorAdmision.SolicitudValida();
        var ana = new Persona("Pasaporte", "ab012", "Ana", "Díaz", "3011234567", "11001", "Calle 10", "María");
        datos["remitente"] = ana;
        await RegistrarAsync(datos);

        datos["remitente"] = ana with { Direccion = "Carrera 20" };
        await RegistrarAsync(datos);
        const string consulta = Clientes + "?tipoDocumento=Pasaporte&documento=Ab012";
        var actual = await operador.GetFromJsonAsync<JsonElement>(consulta);
        Assert.Equal("AB012", actual.GetProperty("documento").GetString());
        Assert.Equal("Carrera 20", actual.GetProperty("direccion").GetString());

        var destinatario = await operador.GetFromJsonAsync<JsonElement>(Clientes + "?tipoDocumento=CC&documento=456");
        Assert.Equal("Luis", destinatario.GetProperty("primerNombre").GetString());

        datos["remitente"] = ana;
        await RegistrarAsync(datos);
        var recuperada = await operador.GetFromJsonAsync<JsonElement>(consulta);
        Assert.Equal("Calle 10", recuperada.GetProperty("direccion").GetString());

        api.EstadoTarifas = HttpStatusCode.ServiceUnavailable;
        var guia = await operador.GetFromJsonAsync<JsonElement>($"{Envios}/1000002");
        Assert.Equal("Carrera 20", guia.GetProperty("remitente").GetProperty("direccion").GetString());
        Assert.Equal(54085.50m, guia.GetProperty("cobro").GetProperty("total").GetDecimal());
        await using var alcance = api.Services.CreateAsyncScope();
        var bd = alcance.ServiceProvider.GetRequiredService<ContextoLectura>();
        Assert.Equal(2, await bd.Set<Cliente>().CountAsync());
        Assert.Equal(3, await bd.HistorialCliente.CountAsync());
    }

    [Fact]
    public async Task ElReporteOrdenaPorLongitudYFiltraAntesDePaginar()
    {
        await using var alcance = api.Services.CreateAsyncScope();
        var bd = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
        var contador = await bd.Set<Consecutivo>().SingleAsync();
        bd.Entry(contador).Property(c => c.UltimoNumero).CurrentValue = 9999998;
        await bd.SaveChangesAsync();
        for (var venta = 0; venta < 3; venta++)
            await RegistrarAsync(ServidorAdmision.SolicitudValida());

        var todas = await operador.GetFromJsonAsync<JsonElement>(Ventas);
        var numeros = todas.GetProperty("ventas").EnumerateArray().Select(v => v.GetProperty("numeroGuia").GetString());
        Assert.Equal(["10000001", "10000000", "9999999"], numeros);

        const string filtro = Ventas + "?prefijoGuia=100&tamano=1";
        var segunda = await operador.GetFromJsonAsync<JsonElement>(filtro + "&pagina=2");
        Assert.Equal(2, segunda.GetProperty("totalRegistros").GetInt32());
        var ventaFiltrada = Assert.Single(segunda.GetProperty("ventas").EnumerateArray());
        Assert.Equal("10000000", ventaFiltrada.GetProperty("numeroGuia").GetString());
        var tercera = await operador.GetFromJsonAsync<JsonElement>(filtro + "&pagina=3");
        Assert.Empty(tercera.GetProperty("ventas").EnumerateArray());
        Assert.Equal(2, tercera.GetProperty("totalRegistros").GetInt32());
    }

    [Fact]
    public async Task ElCambioDePrecioRequiereConfirmacionYNoConsumeElConsecutivo()
    {
        var datos = ServidorAdmision.SolicitudValida();
        datos["totalAceptado"] = 45000m;
        using var cambio = await operador.PostAsJsonAsync(Envios, datos);
        Assert.Equal(HttpStatusCode.Conflict, cambio.StatusCode);
        var aviso = await cambio.Content.ReadFromJsonAsync<JsonElement>();
        var nuevoTotal = aviso.GetProperty("cotizacion").GetProperty("total").GetDecimal();
        Assert.Equal(54085.50m, nuevoTotal);
        datos["totalAceptado"] = nuevoTotal;
        Assert.Equal("1000001", await RegistrarAsync(datos));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.UnprocessableEntity, HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.BadGateway, HttpStatusCode.ServiceUnavailable)]
    public async Task UnRechazoDeTarifasNoCreaClientesNiVentas(HttpStatusCode externo, HttpStatusCode esperado)
    {
        api.EstadoTarifas = externo;
        using var respuesta = await operador.PostAsJsonAsync(Envios, ServidorAdmision.SolicitudValida());
        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        if (externo == HttpStatusCode.BadRequest)
        {
            var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Revisa el peso y las medidas del paquete.", error.GetProperty("detail").GetString());
        }
        await using var alcance = api.Services.CreateAsyncScope();
        var bd = alcance.ServiceProvider.GetRequiredService<ContextoLectura>();
        Assert.False(await bd.Set<Cliente>().AnyAsync());
        Assert.False(await bd.Guias.AnyAsync());
        Assert.Equal(1000000L, (await bd.Set<Consecutivo>().SingleAsync()).UltimoNumero);
    }

    [Fact]
    public async Task SiFaltaElConsecutivoNoSeExponeElErrorInternoNiQuedanDatosParciales()
    {
        await using var alcance = api.Services.CreateAsyncScope();
        var bd = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
        await bd.Set<Consecutivo>().ExecuteDeleteAsync();

        using var respuesta = await operador.PostAsJsonAsync(Envios, ServidorAdmision.SolicitudValida());
        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("No se pudo completar la operación.", error.GetProperty("detail").GetString());
        Assert.False(await bd.Set<Cliente>().AnyAsync());
        Assert.False(await bd.HistorialCliente.AnyAsync());
        Assert.False(await bd.Guias.AnyAsync());

        var carga = alcance.ServiceProvider.GetRequiredService<DatosIniciales>();
        Assert.Equal(1, await carga.InsertarFaltantesAsync());
        Assert.Equal("1000001", await RegistrarAsync(ServidorAdmision.SolicitudValida()));
    }

    [Fact]
    public async Task RepetirLaCargaInicialConservaElCatalogoYElConsecutivo()
    {
        await RegistrarAsync(ServidorAdmision.SolicitudValida());
        await using var alcance = api.Services.CreateAsyncScope();
        var datos = alcance.ServiceProvider.GetRequiredService<DatosIniciales>();
        Assert.Equal(0, await datos.InsertarFaltantesAsync());
        var ciudades = await operador.GetFromJsonAsync<JsonElement>("/api/v1/ciudades");
        Assert.Equal(32, ciudades.GetArrayLength());
        Assert.Equal("1000002", await RegistrarAsync(ServidorAdmision.SolicitudValida()));
    }

    [Theory]
    [InlineData(Clientes + "?tipoDocumento=CC&documento=ZZ", HttpStatusCode.BadRequest)]
    [InlineData(Clientes + "?tipoDocumento=NIT&documento=012345", HttpStatusCode.NotFound)]
    [InlineData(Envios + "/1000001", HttpStatusCode.NotFound)]
    public async Task LaConsultaDistingueDatosInvalidosYRegistrosInexistentes(string ruta, HttpStatusCode esperado)
    {
        using var respuesta = await operador.GetAsync(ruta);
        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("remitente")]
    [InlineData("destinatario")]
    public async Task UnaDireccionDe150CaracteresSeAdmiteYUnaDe151NoConsumeGuia(string persona)
    {
        var datos = ServidorAdmision.SolicitudValida();
        var direccion = new string('A', 150);
        var contacto = new Persona("CC", "1234", "Ana", "Díaz", "3011234567", "11001", direccion);
        datos[persona] = contacto with { Direccion = direccion + "A" };
        using var rechazo = await operador.PostAsJsonAsync(Envios, datos);

        Assert.Equal(HttpStatusCode.BadRequest, rechazo.StatusCode);
        var error = await rechazo.Content.ReadFromJsonAsync<JsonElement>();
        var mensajes = error.GetProperty("errors").GetProperty($"{persona}.direccion");
        Assert.Contains("150", mensajes[0].GetString());

        datos[persona] = contacto;
        Assert.Equal("1000001", await RegistrarAsync(datos));
    }

    private async Task<string> RegistrarAsync(Dictionary<string, object> datos)
    {
        using var respuesta = await operador.PostAsJsonAsync(Envios, datos);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var venta = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return venta.GetProperty("numeroGuia").GetString()!;
    }
}

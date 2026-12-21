using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Persistencia.Contextos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Integracion;

public sealed class ApiTarifasPruebas(ServidorTarifas servidor) : IClassFixture<ServidorTarifas>
{
    private const string Vigente = "/api/v1/tarifas/vigente";
    private const string Cotizacion = "/api/v1/envios/cotizacion";
    private static readonly object Paquete = new { peso = 4, largo = 0.4m, ancho = 0.3m, alto = 0.2m, valorDeclarado = 80000 };

    [Fact]
    public async Task ElPermisoNoReemplazaLaIdentidadDelUsuario()
    {
        foreach (var token in new[] { servidor.TokenSinIdentificador, servidor.TokenIdentificadorVacio })
        {
            using var cliente = servidor.CrearNavegador(token);
            using var respuesta = await cliente.GetAsync(Vigente);
            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }
    }

    [Fact]
    public async Task RechazaElJsonIncompletoConUnMensajeDeFormato()
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        using var cuerpo = new StringContent("{", System.Text.Encoding.UTF8, "application/json");

        using var respuesta = await cliente.PostAsync(Cotizacion, cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Revisa el formato de la solicitud.", problema.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("peso")]
    [InlineData("largo")]
    [InlineData("ancho")]
    [InlineData("alto")]
    [InlineData("valorDeclarado")]
    public async Task RechazaNumerosEntreComillasAlCotizar(string campo)
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var datos = JsonSerializer.SerializeToNode(Paquete)!;
        datos[campo] = datos[campo]!.ToJsonString();

        using var respuesta = await cliente.PostAsJsonAsync(Cotizacion, datos);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task RechazaUnPrecioEntreComillasSinCambiarLaTarifaVigente()
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var tarifa = (await cliente.GetFromJsonAsync<JsonObject>(Vigente))!;
        tarifa["precioBase"] = "50000";

        using var respuesta = await cliente.PutAsJsonAsync(Vigente, tarifa);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var vigente = await cliente.GetFromJsonAsync<TarifaVigenteDto>(Vigente);
        Assert.Equal(tarifa["idTarifa"]!.GetValue<int>(), vigente!.IdTarifa);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SiElFleteOElVolumenDesbordanElDecimalDevuelveUnErrorDeEntrada(bool pesoExtremo)
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var datos = new
        {
            peso = pesoExtremo ? decimal.MaxValue : 1,
            largo = pesoExtremo ? 1 : decimal.MaxValue,
            ancho = 2, alto = 0.5m, valorDeclarado = 80000
        };

        using var respuesta = await cliente.PostAsJsonAsync(Cotizacion, datos);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Revisa el peso y las medidas del paquete.", problema.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task SinTarifaInicialNoSeDevuelvenPreciosNiDetallesInternos()
    {
        await using var vacio = new ServidorTarifas();
        using var cliente = vacio.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);

        using var consulta = await cliente.GetAsync(Vigente);
        using var cotizacion = await cliente.PostAsJsonAsync(Cotizacion, Paquete);

        foreach (var respuesta in new[] { consulta, cotizacion })
        {
            Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
            var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("No se pudo completar la operación.", problema.GetProperty("detail").GetString());
            Assert.DoesNotContain("InvalidOperationException", problema.GetRawText());
            Assert.False(problema.TryGetProperty("total", out _));
        }
    }

    [Fact]
    public async Task LaPeticionHttpRedirigeAlPuertoSeguro()
    {
        using var cliente = servidor.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            AllowAutoRedirect = false
        });

        var respuesta = await cliente.GetAsync(Vigente);
        Assert.Equal(HttpStatusCode.TemporaryRedirect, respuesta.StatusCode);
        Assert.Equal(new Uri(ServidorTarifas.Origen + Vigente), respuesta.Headers.Location);
    }

    [Fact]
    public async Task LaDocumentacionSoloSePublicaEnDesarrollo()
    {
        using var desarrollo = servidor.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await desarrollo.GetAsync("/openapi.yaml")).StatusCode);
        await using var instancia = servidor.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var produccion = instancia.CreateClient();
        produccion.DefaultRequestHeaders.Add("Cookie", $"__Host-sesion={servidor.Token}");
        Assert.Equal(HttpStatusCode.NotFound, (await produccion.GetAsync("/openapi.yaml")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await produccion.GetAsync("/swagger/index.html")).StatusCode);
    }

    [Theory]
    [InlineData(ServidorTarifas.Origen, true)]
    [InlineData("https://otro.example", false)]
    public async Task CorsSoloPermiteElOrigenConfigurado(string origen, bool permitido)
    {
        using var cliente = servidor.CreateClient();
        using var solicitud = new HttpRequestMessage(HttpMethod.Options, Cotizacion);
        solicitud.Headers.Add("Origin", origen);
        solicitud.Headers.Add("Access-Control-Request-Method", "POST");
        solicitud.Headers.Add("Access-Control-Request-Headers", "content-type");
        var respuesta = await cliente.SendAsync(solicitud);

        Assert.Equal(permitido, respuesta.Headers.Contains("Access-Control-Allow-Origin"));
        if (permitido)
            Assert.Equal(origen, respuesta.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task SinSesionRechazaConsultarEditarYCotizar()
    {
        using var cliente = servidor.CreateClient();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(Vigente)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PutAsJsonAsync(Vigente, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
    }

    [Theory]
    [InlineData("Operador")]
    [InlineData("Consulta")]
    public async Task AmbosRolesPuedenConsultarLaTarifaYCotizar(string rol)
    {
        var token = rol == "Operador" ? servidor.Token : servidor.TokenConsulta;
        using var cliente = servidor.CrearNavegador(token);
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);

        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(Vigente)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
    }

    [Fact]
    public async Task SinPermisoDeTarifasSeDeniegaElAccesoAunqueSeaOperador()
    {
        using var navegador = servidor.CrearNavegador(servidor.TokenSinLecturaTarifas);
        navegador.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        using var interno = servidor.CreateClient();
        interno.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", servidor.TokenSinLecturaTarifas);

        Assert.Equal(HttpStatusCode.Forbidden, (await navegador.GetAsync(Vigente)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await navegador.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await interno.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
    }

    [Fact]
    public async Task DevuelveLaVersionVigenteYLosRangosOrdenadosSinFechasInternas()
    {
        using var cliente = servidor.CrearNavegador();
        var tarifa = await cliente.GetFromJsonAsync<JsonElement>(Vigente);

        Assert.Equal(1.2m, tarifa.GetProperty("volumenMaximo").GetDecimal());
        Assert.Equal(5, tarifa.GetProperty("recargos").GetArrayLength());
        Assert.Equal(0, tarifa.GetProperty("recargos")[0].GetProperty("desde").GetDecimal());
        Assert.False(tarifa.TryGetProperty("fechaCreacion", out _));
        Assert.True(tarifa.GetProperty("idTarifa").GetInt32() > 0);
    }

    [Fact]
    public async Task ElNavegadorDebeIncluirOrigenExactoYEnviarJson()
    {
        using var cliente = servidor.CrearNavegador();
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
        cliente.DefaultRequestHeaders.Add("Origin", "https://otro.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
        cliente.DefaultRequestHeaders.Remove("Origin");
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var respuesta = await cliente.PostAsync(Cotizacion, new StringContent("texto"));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
    }

    [Fact]
    public async Task BearerSoloPermiteCotizarSinCookie()
    {
        using var cliente = servidor.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", servidor.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(Vigente)).StatusCode);
        var respuesta = await cliente.PostAsJsonAsync(Cotizacion, Paquete);
        respuesta.EnsureSuccessStatusCode();
        var cobro = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(54085.50m, cobro.GetProperty("total").GetDecimal());
        Assert.Equal(1, cobro.GetProperty("idTarifa").GetInt32());
        Assert.Equal(45000, cobro.GetProperty("precioBase").GetDecimal());
        Assert.Equal(5, cobro.GetProperty("kilosBase").GetDecimal());
        Assert.Equal(2000, cobro.GetProperty("precioKiloExtra").GetDecimal());

        cliente.DefaultRequestHeaders.Add("Cookie", $"__Host-sesion={servidor.Token}");
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
    }

    [Fact]
    public async Task InformaTodosLosCamposNoPositivos()
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var respuesta = await cliente.PostAsJsonAsync(Cotizacion, new { peso = -1, largo = 0, ancho = -2, alto = 0, valorDeclarado = -5 });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var fallo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var errores = fallo.GetProperty("errors");
        foreach (var campo in new[] { "peso", "largo", "ancho", "alto", "valorDeclarado" })
            Assert.True(errores.TryGetProperty(campo, out _));
    }

    public static TheoryData<decimal, decimal, decimal, decimal, decimal, decimal, decimal> CotizacionesAdmitidas =>
        new()
        {
            { 4, 0.4m, 0.3m, 0.2m, 80000, 0.024m, 54085.50m },
            { 8, 0.5m, 0.5m, 0.4m, 600000, 0.100m, 62207.25m },
            { 15, 1, 1, 1, 1200000, 1.000m, 80444m },
            { 5, 1.2m, 1, 1, 1500000, 1.2m, 55692m }
        };

    [Theory]
    [MemberData(nameof(CotizacionesAdmitidas))]
    public async Task CotizaLosTresEjemplosYAdmiteLosLimitesExactos(decimal peso, decimal largo, decimal ancho,
        decimal alto, decimal valorDeclarado, decimal volumen, decimal total)
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        using var respuesta = await cliente.PostAsJsonAsync(Cotizacion, new { peso, largo, ancho, alto, valorDeclarado });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cobro = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(volumen, cobro.GetProperty("volumen").GetDecimal());
        Assert.Equal(total, cobro.GetProperty("total").GetDecimal());
    }

    public static TheoryData<decimal, decimal, decimal, decimal, string> Excesos =>
        new()
        {
            { 2, 1, 1, 80000, "Volumen excedido" },
            { 1.21m, 1, 1, 80000, "Volumen excedido" },
            { 1.5m, 1, 0.9m, 80000, "Volumen excedido" },
            { 1, 1, 1, 1500001, "Valor declarado excedido" }
        };

    [Theory]
    [MemberData(nameof(Excesos))]
    public async Task RechazaExcesosConElMotivo(decimal largo, decimal ancho, decimal alto,
        decimal valorDeclarado, string titulo)
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        using var respuesta = await cliente.PostAsJsonAsync(Cotizacion, new { peso = 1, largo, ancho, alto, valorDeclarado });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(titulo, problema.GetProperty("title").GetString());
    }

    [Fact]
    public async Task ConsultaYCotizaSinAbrirElContextoDeEscritura()
    {
        await using var instancia = servidor.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(servicios =>
                servicios.AddScoped<ContextoEscritura>(_ => throw new InvalidOperationException("Escritura no disponible."))));
        using var cliente = instancia.CreateClient();
        cliente.DefaultRequestHeaders.Add("Cookie", $"__Host-sesion={servidor.Token}");
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);

        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(Vigente)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync(Cotizacion, Paquete)).StatusCode);
    }

    [Fact]
    public async Task ElUsuarioDeConsultaNoPuedeGuardarUnaTarifa()
    {
        using var cliente = servidor.CrearNavegador(servidor.TokenConsulta);
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var tarifa = await cliente.GetFromJsonAsync<TarifaVigenteDto>(Vigente);
        using var respuesta = await cliente.PutAsJsonAsync(Vigente, tarifa);
        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task UnaTarifaConRangosIncompletosSeRechazaSinCambiarLaVersion()
    {
        using var cliente = servidor.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var tarifa = (await cliente.GetFromJsonAsync<TarifaVigenteDto>(Vigente))!;
        var incompleta = tarifa with { Recargos = tarifa.Recargos.Skip(1).ToList() };
        using var respuesta = await cliente.PutAsJsonAsync(Vigente, incompleta);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(error.GetProperty("errors").TryGetProperty("recargos", out _));
        var vigente = await cliente.GetFromJsonAsync<TarifaVigenteDto>(Vigente);
        Assert.Equal(tarifa.IdTarifa, vigente!.IdTarifa);
    }

    [Fact]
    public async Task AlGuardarSeCotizaConLaNuevaVersionYSeRechazanEdicionesDesactualizadas()
    {
        await using var instancia = new ServidorTarifas();
        await instancia.InitializeAsync();
        using var cliente = instancia.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);
        var original = (await cliente.GetFromJsonAsync<TarifaVigenteDto>(Vigente))!;
        using var guardado = await cliente.PutAsJsonAsync(Vigente, original with { PrecioBase = 50000m });
        Assert.Equal(HttpStatusCode.OK, guardado.StatusCode);
        var nueva = (await guardado.Content.ReadFromJsonAsync<TarifaVigenteDto>())!;
        Assert.True(nueva.IdTarifa > original.IdTarifa);

        using var conflicto = await cliente.PutAsJsonAsync(Vigente, original with { PrecioBase = 60000m });
        Assert.Equal(HttpStatusCode.Conflict, conflicto.StatusCode);

        using var respuesta = await cliente.PostAsJsonAsync(Cotizacion, Paquete);
        respuesta.EnsureSuccessStatusCode();
        var cobro = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(nueva.IdTarifa, cobro.GetProperty("idTarifa").GetInt32());
        Assert.Equal(60095m, cobro.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task VuelveALeerElPrecioEnCadaSolicitud()
    {
        await using var instancia = new ServidorTarifas();
        await instancia.InitializeAsync();
        using var cliente = instancia.CrearNavegador();
        cliente.DefaultRequestHeaders.Add("Origin", ServidorTarifas.Origen);

        var inicial = await cliente.GetFromJsonAsync<JsonElement>(Vigente);
        Assert.Equal(45000, inicial.GetProperty("precioBase").GetDecimal());

        using (var alcance = instancia.Services.CreateScope())
        {
            var contexto = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
            var tarifa = contexto.Tarifas.Single();
            contexto.Entry(tarifa).Property(t => t.PrecioBase).CurrentValue = 50000;
            await contexto.SaveChangesAsync();
        }

        var respuesta = await cliente.PostAsJsonAsync(Cotizacion, Paquete);
        var cobro = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(60095, cobro.GetProperty("total").GetDecimal());
    }
}

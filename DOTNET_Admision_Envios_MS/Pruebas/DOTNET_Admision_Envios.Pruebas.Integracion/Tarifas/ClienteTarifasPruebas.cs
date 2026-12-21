using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using DOTNET_Admision_Envios.Integracion;
using DOTNET_Admision_Envios.Integracion.Tarifas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Tarifas;

public class ClienteTarifasPruebas
{
    private static readonly DatosPaquete Paquete = new(4m, 0.4m, 0.3m, 0.2m, 80000m);

    [Theory]
    [InlineData("Tarifas:Url", "http://tarifas.test")]
    [InlineData("Tarifas:TiempoEspera", "00:00:00")]
    [InlineData("Tarifas:ConexionesMaximas", "0")]
    public void RechazaConfiguracionesInvalidasDelCliente(string clave, string valor)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
        configuracion["Tarifas:Url"] = "https://tarifas.test";
        configuracion[clave] = valor;
        var servicios = new ServiceCollection();
        servicios.AgregarIntegracion(configuracion);
        using var proveedor = servicios.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => proveedor.GetRequiredService<IServicioTarifas>());
    }

    [Fact]
    public async Task SinSesionElManejadorImpideEnviarElPaqueteATarifas()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
        configuracion["Tarifas:Url"] = "https://tarifas.test";
        var servicios = new ServiceCollection();
        servicios.AgregarIntegracion(configuracion);
        servicios.AddHttpClient(nameof(IServicioTarifas)).ConfigurePrimaryHttpMessageHandler(
            () => new Transporte(_ => throw new InvalidOperationException("No se esperaba una petición HTTP.")));
        await using var proveedor = servicios.BuildServiceProvider();

        var resultado = await proveedor.GetRequiredService<IServicioTarifas>().CotizarAsync(Paquete, default);

        Assert.Equal(TipoError.NoAutorizado, resultado.Error!.Tipo);
    }

    [Fact]
    public async Task SoloEnviaElPaqueteYRecibeLosParametrosParaLaReimpresion()
    {
        using var cliente = ClienteConRespuesta(async solicitud =>
        {
            Assert.Equal(HttpMethod.Post, solicitud.Method);
            Assert.Equal("/api/v1/envios/cotizacion", solicitud.RequestUri!.AbsolutePath);
            using var cuerpo = JsonDocument.Parse(await solicitud.Content!.ReadAsStringAsync());
            var campos = cuerpo.RootElement.EnumerateObject().Select(c => c.Name).Order().ToArray();
            Assert.Equal(["alto", "ancho", "largo", "peso", "valorDeclarado"], campos);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    idTarifa = 1, precioBase = 45000, kilosBase = 5, precioKiloExtra = 2000,
                    volumen = 0.024, flete = 45000, tasaRecargo = 0.01, recargo = 450, subtotal = 45450,
                    porcentajeIva = 0.19, iva = 8635.50, total = 54085.50
                })
            };
        });

        var resultado = await new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(2000m, resultado.Valor.PrecioKiloExtra);
        Assert.Equal(54085.50m, resultado.Valor.Total);
    }

    [Fact]
    public async Task ConservaElMotivoDeRechazo()
    {
        using var cliente = ClienteConRespuesta(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
        {
            Content = JsonContent.Create(new { detail = "El paquete supera el volumen máximo." })
        }));
        var resultado = await new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(TipoError.ReglaDeNegocio, resultado.Error!.Tipo);
        Assert.Contains("volumen", resultado.Error.Detalle);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task UnaRespuestaIncompletaOFallidaImpideVender(HttpStatusCode estado)
    {
        using var cliente = ClienteConRespuesta(_ => Task.FromResult(new HttpResponseMessage(estado)
        {
            Content = JsonContent.Create(new { total = 54085.50 })
        }));
        var resultado = await new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(TipoError.NoDisponible, resultado.Error!.Tipo);
    }

    [Fact]
    public async Task UnaRespuestaExitosaSinCotizacionNoAutorizaLaVenta()
    {
        using var cliente = ClienteConRespuesta(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create<object?>(null)
        }));
        var resultado = await new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(TipoError.NoDisponible, resultado.Error!.Tipo);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, TipoError.Validacion)]
    [InlineData(HttpStatusCode.UnprocessableEntity, TipoError.ReglaDeNegocio)]
    public async Task UnRechazoSinDetalleMantieneUnMensajeUtil(HttpStatusCode estado, TipoError tipo)
    {
        using var cliente = ClienteConRespuesta(_ => Task.FromResult(new HttpResponseMessage(estado)
        {
            Content = JsonContent.Create(new { })
        }));
        var resultado = await new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(tipo, resultado.Error!.Tipo);
        Assert.Contains("valor declarado", resultado.Error.Detalle);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UnaInterrupcionDeRedOUnTiempoAgotadoImpidenCotizar(bool demora)
    {
        Exception error = demora
            ? new TaskCanceledException("Tiempo agotado")
            : new HttpRequestException("Sin conexión");
        using var cliente = ClienteConRespuesta(_ => throw error);
        var resultado = await new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance).CotizarAsync(Paquete, default);
        Assert.Equal(TipoError.NoDisponible, resultado.Error!.Tipo);
    }

    [Fact]
    public async Task LaCancelacionDelUsuarioNoSeInformaComoFallaDeTarifas()
    {
        using var cancelacion = new CancellationTokenSource();
        using var cliente = ClienteConRespuesta(_ =>
        {
            cancelacion.Cancel();
            return Task.FromCanceled<HttpResponseMessage>(cancelacion.Token);
        });
        var tarifas = new ClienteTarifas(cliente, NullLogger<ClienteTarifas>.Instance);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tarifas.CotizarAsync(Paquete, cancelacion.Token));
    }

    private static HttpClient ClienteConRespuesta(Func<HttpRequestMessage, Task<HttpResponseMessage>> respuesta) =>
        new(new Transporte(respuesta)) { BaseAddress = new Uri("https://tarifas.test") };

    private sealed class Transporte(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => responder(request);
    }
}

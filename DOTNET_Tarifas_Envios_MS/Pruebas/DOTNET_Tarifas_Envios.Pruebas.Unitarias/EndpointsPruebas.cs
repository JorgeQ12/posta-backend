using System.Reflection;
using System.Text.Json;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas;
using DOTNET_Tarifas_Envios.Api.Respuestas;
using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Unitarias;

public sealed class EndpointsPruebas : IDisposable
{
    private readonly Mock<ISender> mediador = new(MockBehavior.Strict);
    private readonly ServiceProvider proveedor;
    private readonly Rutas rutas;
    private readonly CancellationTokenSource cancelacion = new();

    public EndpointsPruebas()
    {
        proveedor = new ServiceCollection().AddLogging().AddRouting()
            .AddSingleton(mediador.Object).BuildServiceProvider();
        rutas = new Rutas(proveedor);
        new TarifaEndpoints().AddRoutes(rutas);
        new EnvioEndpoints().AddRoutes(rutas);
    }

    [Fact]
    public async Task LaConsultaDevuelveLaTarifaDelMediadorConPermisoDeLectura()
    {
        var token = cancelacion.Token;
        var consultar = Manejador<Func<ISender, CancellationToken, Task<IResult>>>(
            "GET", "/api/v1/tarifas/vigente", "tarifas.leer");
        var vigente = new TarifaVigenteDto(2, 10000, 3, 500, 1, 100000, 0, [new(0, 100000, 0)]);
        mediador.Setup(m => m.Send(It.IsAny<ConsultarTarifaVigenteConsulta>(), token))
            .ReturnsAsync(Resultado<TarifaVigenteDto>.Correcto(vigente));

        var respuesta = await consultar(mediador.Object, token);

        Assert.Same(vigente, Assert.IsType<Ok<TarifaVigenteDto>>(respuesta).Value);
    }

    [Fact]
    public async Task LaActualizacionExigePermisoDeEdicionYComunicaElConflicto()
    {
        var token = cancelacion.Token;
        var actualizar = Manejador<Func<ActualizarTarifaVigenteComando, ISender, CancellationToken, Task<IResult>>>(
            "PUT", "/api/v1/tarifas/vigente", "tarifas.editar");
        var comando = new ActualizarTarifaVigenteComando(2, 10000, 3, 500, 1, 100000, 0, [new(0, 100000, 0)]);
        var fallo = new Error(TipoError.Conflicto, "La tarifa cambió", "Recarga la versión.");
        mediador.Setup(m => m.Send(comando, token)).ReturnsAsync(Resultado<TarifaVigenteDto>.Fallo(fallo));

        var respuesta = await actualizar(comando, mediador.Object, token);

        var problema = Assert.IsType<ProblemHttpResult>(respuesta);
        Assert.Equal(409, problema.StatusCode);
        Assert.Equal(fallo.Detalle, problema.ProblemDetails.Detail);
    }

    [Fact]
    public async Task LaCotizacionExigeLecturaYExplicaElRechazoDeUnPaquete()
    {
        var token = cancelacion.Token;
        var cotizar = Manejador<Func<CotizarEnvioConsulta, ISender, CancellationToken, Task<IResult>>>(
            "POST", "/api/v1/envios/cotizacion", "tarifas.leer");
        var consulta = new CotizarEnvioConsulta(5, 4, 1, 1, 30000);
        var fallo = new Error(TipoError.ReglaDeNegocio, "Volumen excedido", "Revisa las dimensiones.");
        mediador.Setup(m => m.Send(consulta, token)).ReturnsAsync(Resultado<CotizarEnvioRespuesta>.Fallo(fallo));

        var respuesta = await cotizar(consulta, mediador.Object, token);

        var problema = Assert.IsType<ProblemHttpResult>(respuesta);
        Assert.Equal(422, problema.StatusCode);
        Assert.Equal(fallo.Titulo, problema.ProblemDetails.Title);
    }

    [Fact]
    public void LosErroresDeValidacionUsanLasRutasJsonDeCadaCampo()
    {
        var resultado = Resultado<TarifaVigenteDto>.Invalido(new Dictionary<string, string[]>
        {
            ["Recargos[0].Hasta"] = ["Rango vacío"],
            ["PrecioBase"] = ["Importe incorrecto"]
        });

        var error = Assert.IsType<ProblemHttpResult>(resultado.ConvertirEnRespuestaHttp());
        var detalle = Assert.IsType<HttpValidationProblemDetails>(error.ProblemDetails);

        Assert.Equal(400, error.StatusCode);
        Assert.Equal(["Rango vacío"], detalle.Errors["recargos[0].hasta"]);
        Assert.Equal(["Importe incorrecto"], detalle.Errors["precioBase"]);
    }

    [Fact]
    public void LaValidacionSinCamposSeDevuelveComoProblemaGeneralDeLaSolicitud()
    {
        var error = new Error(TipoError.Validacion, "Datos incorrectos", "Revisa el peso.");
        var respuesta = Resultado<CotizarEnvioRespuesta>.Fallo(error).ConvertirEnRespuestaHttp();

        var problema = Assert.IsType<ProblemHttpResult>(respuesta);
        Assert.Equal(400, problema.StatusCode);
        Assert.Equal(error.Detalle, problema.ProblemDetails.Detail);
    }

    [Fact]
    public void UnFalloNecesitaUnErrorConUnaCorrespondenciaHttpDefinida()
    {
        Assert.Throws<ArgumentNullException>(() => Resultado<TarifaVigenteDto>.Fallo(null!));
        var fallo = Resultado<TarifaVigenteDto>.Fallo(new Error((TipoError)99, "Otro", "Desconocido"));
        Assert.Throws<ArgumentOutOfRangeException>(() => fallo.ConvertirEnRespuestaHttp());
    }

    [Theory]
    [InlineData(413, "Revisa el formato de la solicitud.")]
    [InlineData(500, "No se pudo completar la operación.")]
    public async Task ElManejadorOcultaLosDetallesInternosYConservaElEstadoDeLaSolicitud(int estado, string detalle)
    {
        var tipo = Assert.Single(typeof(TarifaEndpoints).Assembly.DefinedTypes,
            t => typeof(IExceptionHandler).IsAssignableFrom(t));
        var manejador = (IExceptionHandler)ActivatorUtilities.CreateInstance(proveedor, tipo);
        var contexto = new DefaultHttpContext { RequestServices = proveedor };
        using var cuerpo = new MemoryStream();
        contexto.Response.Body = cuerpo;
        Exception error = estado == 500
            ? new InvalidOperationException("Detalle interno")
            : new BadHttpRequestException("Detalle interno", estado);

        Assert.True(await manejador.TryHandleAsync(contexto, error, cancelacion.Token));

        Assert.Equal(estado, contexto.Response.StatusCode);
        using var problema = JsonDocument.Parse(cuerpo.ToArray());
        Assert.Equal(detalle, problema.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain(error.Message, problema.RootElement.GetRawText());
    }

    // Obtiene el delegado registrado por Carter sin construir un host ni enviar solicitudes HTTP.
    private T Manejador<T>(string metodo, string ruta, string permiso) where T : Delegate
    {
        var endpoints = rutas.DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>();
        var endpoint = Assert.Single(endpoints, e => e.RoutePattern.RawText == ruta &&
            e.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods.Contains(metodo));
        Assert.Equal(permiso, endpoint.Metadata.GetRequiredMetadata<IAuthorizeData>().Policy);
        Assert.Null(endpoint.Metadata.GetMetadata<IAllowAnonymous>());
        return endpoint.Metadata.GetRequiredMetadata<MethodInfo>().CreateDelegate<T>();
    }

    private sealed class Rutas(IServiceProvider servicios) : IEndpointRouteBuilder
    {
        public IServiceProvider ServiceProvider => servicios;
        public ICollection<EndpointDataSource> DataSources { get; } = [];
        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
    }

    public void Dispose()
    {
        cancelacion.Dispose();
        proveedor.Dispose();
    }
}

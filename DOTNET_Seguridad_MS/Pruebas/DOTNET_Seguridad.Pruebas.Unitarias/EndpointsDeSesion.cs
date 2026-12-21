using DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion;
using DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Comandos;
using DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Consultas;
using DOTNET_Seguridad.Api.Respuestas;
using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.CerrarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class EndpointsDeSesion
{
    [Fact]
    public void SoloElInicioPermiteUnaSolicitudAnonima()
    {
        using var servicios = new ServiceCollection().AddRouting().AddLogging()
            .AddSingleton(Mock.Of<ISender>()).BuildServiceProvider();
        var rutas = new Mock<IEndpointRouteBuilder>();
        rutas.SetupGet(r => r.ServiceProvider).Returns(servicios);
        rutas.SetupGet(r => r.DataSources).Returns(new List<EndpointDataSource>());

        new SesionEndpoints().AddRoutes(rutas.Object);

        var endpoints = rutas.Object.DataSources.SelectMany(d => d.Endpoints).Cast<RouteEndpoint>()
            .ToDictionary(e => Assert.Single(e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods));
        Assert.Equal(["DELETE", "GET", "POST"], endpoints.Keys.Order());
        Assert.All(endpoints.Values, e => Assert.Equal("/api/v1/sesion", e.RoutePattern.RawText?.TrimEnd('/')));
        Assert.NotNull(endpoints["POST"].Metadata.GetMetadata<IAllowAnonymous>());
        foreach (var metodo in new[] { "GET", "DELETE" })
        {
            Assert.NotNull(endpoints[metodo].Metadata.GetMetadata<IAuthorizeData>());
            Assert.Null(endpoints[metodo].Metadata.GetMetadata<IAllowAnonymous>());
        }
    }

    [Fact]
    public async Task ElInicioRetornaLaRespuestaDelMediadorYPropagaLaCancelacion()
    {
        using var cancelacion = new CancellationTokenSource();
        var comando = new IniciarSesionComando { Usuario = "ana", Clave = "ejemplo" };
        var datos = new IniciarSesionRespuesta("ana", DateTime.UtcNow.AddMinutes(3), "Consulta", ["ventas.leer"]);
        var mediador = new Mock<ISender>(MockBehavior.Strict);
        mediador.Setup(m => m.Send(comando, cancelacion.Token)).ReturnsAsync(Resultado<IniciarSesionRespuesta>.Correcto(datos));

        var respuesta = await IniciarSesionEndpoint.Manejar(comando, mediador.Object, cancelacion.Token);

        Assert.Equal(datos, Assert.IsType<Ok<IniciarSesionRespuesta>>(respuesta).Value);
    }

    [Fact]
    public async Task ConsultarSinSesionDevuelveNoAutorizado()
    {
        var mediador = new Mock<ISender>();
        var error = new Error(TipoError.NoAutorizado, "Sesión inválida", "Inicia sesión.");
        mediador.Setup(m => m.Send(It.IsAny<ConsultarSesionConsulta>(), default))
            .ReturnsAsync(Resultado<ConsultarSesionRespuesta>.Fallo(error));

        var respuesta = await ConsultarSesionEndpoint.Manejar(mediador.Object, default);

        var problema = Assert.IsType<ProblemHttpResult>(respuesta);
        Assert.Equal(401, problema.StatusCode);
        Assert.Equal(error.Detalle, problema.ProblemDetails.Detail);
    }

    [Fact]
    public async Task ElCierreCorrectoNoDevuelveContenido()
    {
        var mediador = new Mock<ISender>();
        mediador.Setup(m => m.Send(It.IsAny<CerrarSesionComando>(), default))
            .ReturnsAsync(Resultado<Unit>.Correcto(Unit.Value));

        Assert.IsType<NoContent>(await CerrarSesionEndpoint.Manejar(mediador.Object, default));
    }

    [Fact]
    public void LosErroresDeValidacionRespetanLosNombresJsonEnCadaNivel()
    {
        var resultado = Resultado<Unit>.Invalido(new Dictionary<string, string[]> { ["Cuenta.Usuario"] = ["Falta el usuario."] });

        var respuesta = Assert.IsType<ProblemHttpResult>(resultado.ConvertirEnRespuestaHttp());

        Assert.Equal(400, respuesta.StatusCode);
        var detalle = Assert.IsAssignableFrom<HttpValidationProblemDetails>(respuesta.ProblemDetails);
        Assert.Equal("Falta el usuario.", Assert.Single(detalle.Errors["cuenta.usuario"]));
    }

    [Fact]
    public void UnErrorDeValidacionGeneralConservaElDetalleSinExigirCampos()
    {
        var resultado = Resultado<Unit>.Fallo(new Error(TipoError.Validacion, "Inválido", "Revisa el formulario."));

        var problema = Assert.IsType<ProblemHttpResult>(resultado.ConvertirEnRespuestaHttp());

        Assert.Equal(400, problema.StatusCode);
        Assert.Equal("Revisa el formulario.", problema.ProblemDetails.Detail);
    }

    [Fact]
    public void UnFalloSinErrorOConTipoDesconocidoNoPuedeConvertirseEnExito()
    {
        Assert.Throws<ArgumentNullException>(() => Resultado<Unit>.Fallo(null!));
        var desconocido = Resultado<Unit>.Fallo(new Error((TipoError)99, "Desconocido", "Sin correspondencia HTTP."));
        Assert.Throws<ArgumentOutOfRangeException>(() => desconocido.ConvertirEnRespuestaHttp());
    }
}

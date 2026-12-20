using Carter;
using DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Comandos;
using DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Consultas;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;

namespace DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion;

public sealed class SesionEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder rutas)
    {
        var sesion = rutas.MapGroup("/api/v1/sesion").WithTags("Sesion");

        sesion.MapPost("", IniciarSesionEndpoint.Manejar)
            .WithName("IniciarSesion")
            .AllowAnonymous()
            .Accepts<IniciarSesionComando>("application/json")
            .Produces<IniciarSesionRespuesta>();

        sesion.MapGet("", ConsultarSesionEndpoint.Manejar)
            .WithName("ConsultarSesion")
            .RequireAuthorization()
            .Produces<ConsultarSesionRespuesta>();

        sesion.MapDelete("", CerrarSesionEndpoint.Manejar)
            .WithName("CerrarSesion")
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent);
    }
}

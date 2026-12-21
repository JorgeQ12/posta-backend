using Carter;
using DOTNET_Admision_Envios.Api.Seguridad;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Comandos;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Consultas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios;

public sealed class EnvioEndpoints : ICarterModule
{
    internal const string ConsultarEnvio = nameof(ConsultarEnvio);

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/envios").WithTags("Envío");
        grupo.MapPost("", RegistrarEnvioEndpoint.Manejar)
            .RequireAuthorization(Permisos.RegistrarEnvios)
            .WithName("RegistrarEnvio").Accepts<RegistrarEnvioSolicitud>("application/json")
            .Produces<RegistrarEnvioRespuesta>(StatusCodes.Status201Created);
        grupo.MapGet("/{numeroGuia}", ConsultarEnvioEndpoint.Manejar)
            .RequireAuthorization(Permisos.LeerEnvios)
            .WithName(ConsultarEnvio).Produces<ConsultarEnvioRespuesta>();
    }
}

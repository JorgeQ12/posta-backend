using Carter;
using DOTNET_Admision_Envios.Api.Seguridad;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Ciudades.Consultas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Ciudades;

public sealed class CiudadEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/ciudades").WithTags("Ciudad");
        grupo.MapGet("", ConsultarCiudadesEndpoint.Manejar)
            .RequireAuthorization(Permisos.LeerEnvios)
            .WithName("ConsultarCiudades").Produces<List<ConsultarCiudadesRespuesta>>();
    }
}

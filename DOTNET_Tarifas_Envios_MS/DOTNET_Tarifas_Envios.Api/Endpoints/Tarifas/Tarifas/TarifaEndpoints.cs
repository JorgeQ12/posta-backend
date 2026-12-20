using Carter;
using DOTNET_Tarifas_Envios.Api.Seguridad;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas.Consultas;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;

namespace DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas;

public sealed class TarifaEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api/v1/tarifas").WithTags("Tarifa");

        grupo.MapGet("/vigente", ConsultarTarifaVigenteEndpoint.Manejar)
            .RequireAuthorization(Permisos.LeerTarifas)
            .WithName("Tarifa_ConsultarTarifaVigente")
            .WithSummary("Consultar la tarifa vigente y sus recargos")
            .Produces<ConsultarTarifaVigenteRespuesta>(StatusCodes.Status200OK);
    }
}

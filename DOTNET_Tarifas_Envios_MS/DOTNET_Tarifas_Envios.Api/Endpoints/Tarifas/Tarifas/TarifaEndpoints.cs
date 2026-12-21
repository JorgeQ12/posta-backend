using Carter;
using DOTNET_Tarifas_Envios.Api.Seguridad;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas.Comandos;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas.Consultas;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;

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

        grupo.MapPut("/vigente", ActualizarTarifaVigenteEndpoint.Manejar)
            .RequireAuthorization(Permisos.EditarTarifas)
            .WithName("Tarifa_ActualizarTarifaVigente")
            .WithSummary("Guardar una nueva versión de la tarifa y sus recargos")
            .Produces<TarifaVigenteDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}

using Carter;
using DOTNET_Tarifas_Envios.Api.Seguridad;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios.Consultas;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

namespace DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios;

public sealed class EnvioEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api/v1/envios").WithTags("Envío");

        grupo.MapPost("/cotizacion", CotizarEnvioEndpoint.Manejar)
            .RequireAuthorization(Permisos.LeerTarifas)
            .WithName("Envio_CotizarEnvio")
            .WithSummary("Cotizar un envío con la tarifa vigente")
            .Accepts<CotizarEnvioConsulta>("application/json")
            .Produces<CotizarEnvioRespuesta>(StatusCodes.Status200OK);
    }
}

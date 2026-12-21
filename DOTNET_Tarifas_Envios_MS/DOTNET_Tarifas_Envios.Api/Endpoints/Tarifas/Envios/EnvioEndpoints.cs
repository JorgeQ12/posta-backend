using Carter;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios.Consultas;
using DOTNET_Tarifas_Envios.Api.Seguridad;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

namespace DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios;

public sealed class EnvioEndpoints : ICarterModule
{
    internal const string RutaCotizacion = "/api/v1/envios/cotizacion";

    public void AddRoutes(IEndpointRouteBuilder rutas)
    {
        rutas.MapPost(RutaCotizacion, CotizarEnvioEndpoint.Manejar)
            .WithTags("Envío")
            .RequireAuthorization(Permisos.LeerTarifas)
            .WithName("Envio_CotizarEnvio")
            .WithSummary("Cotizar un envío con la tarifa vigente")
            .Accepts<CotizarEnvioConsulta>("application/json")
            .Produces<CotizarEnvioRespuesta>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}

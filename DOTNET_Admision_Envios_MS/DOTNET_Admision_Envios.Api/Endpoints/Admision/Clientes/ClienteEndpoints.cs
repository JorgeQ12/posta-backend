using Carter;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Clientes.Consultas;
using DOTNET_Admision_Envios.Api.Seguridad;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Clientes;

public sealed class ClienteEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/clientes").WithTags("Cliente")
            .RequireAuthorization(Permisos.RegistrarEnvios);
        grupo.MapGet("", ConsultarClienteEndpoint.Manejar)
            .WithName("ConsultarCliente").Produces<ConsultarClienteRespuesta>()
            .ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
    }
}

using Carter;
using DOTNET_Admision_Envios.Api.Seguridad;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Reportes.Consultas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Reportes;

public sealed class ReporteEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/reportes/ventas").WithTags("Reporte");
        grupo.MapGet("", ConsultarVentasEndpoint.Manejar)
            .RequireAuthorization(Permisos.LeerVentas)
            .WithName("ConsultarVentas").Produces<ConsultarVentasRespuesta>();
    }
}

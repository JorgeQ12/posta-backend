using DOTNET_Tarifas_Envios.Api.Respuestas;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;
using MediatR;

namespace DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas.Consultas;

internal static class ConsultarTarifaVigenteEndpoint
{
    public static async Task<IResult> Manejar(IMediator mediador, CancellationToken cancelacion) =>
        (await mediador.Send(new ConsultarTarifaVigenteConsulta(), cancelacion)).ConvertirEnRespuestaHttp();
}

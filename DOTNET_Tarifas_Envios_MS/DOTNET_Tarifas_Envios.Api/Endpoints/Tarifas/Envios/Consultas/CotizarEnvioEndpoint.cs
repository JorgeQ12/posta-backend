using DOTNET_Tarifas_Envios.Api.Respuestas;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;
using MediatR;

namespace DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios.Consultas;

internal static class CotizarEnvioEndpoint
{
    public static async Task<IResult> Manejar(CotizarEnvioConsulta consulta, IMediator mediador, CancellationToken cancelacion) =>
        (await mediador.Send(consulta, cancelacion)).ConvertirEnRespuestaHttp();
}

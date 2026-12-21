using DOTNET_Tarifas_Envios.Api.Respuestas;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;
using MediatR;

namespace DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Tarifas.Comandos;

internal static class ActualizarTarifaVigenteEndpoint
{
    public static async Task<IResult> Manejar(ActualizarTarifaVigenteComando comando, IMediator mediador,
        CancellationToken cancelacion) =>
        (await mediador.Send(comando, cancelacion)).ConvertirEnRespuestaHttp();
}

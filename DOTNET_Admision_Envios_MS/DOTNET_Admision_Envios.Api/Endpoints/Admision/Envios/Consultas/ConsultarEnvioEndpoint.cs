using DOTNET_Admision_Envios.Api.Respuestas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;
using MediatR;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Consultas;

internal static class ConsultarEnvioEndpoint
{
    public static async Task<IResult> Manejar(string numeroGuia, ISender mediador, CancellationToken ct) =>
        (await mediador.Send(new ConsultarEnvioConsulta(numeroGuia), ct)).ConvertirEnRespuestaHttp();
}

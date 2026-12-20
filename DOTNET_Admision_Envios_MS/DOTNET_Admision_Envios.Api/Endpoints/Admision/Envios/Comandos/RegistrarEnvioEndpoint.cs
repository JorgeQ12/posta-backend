using DOTNET_Admision_Envios.Api.Respuestas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using MediatR;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Comandos;

internal static class RegistrarEnvioEndpoint
{
    public static async Task<IResult> Manejar(RegistrarEnvioSolicitud solicitud, HttpContext contexto, ISender mediador, CancellationToken ct) =>
        !Guid.TryParse(contexto.User.FindFirst("sub")?.Value, out var operador) || operador == Guid.Empty
            ? Results.Unauthorized()
            : (await mediador.Send(new RegistrarEnvioComando(
                solicitud.Remitente, solicitud.Destinatario, solicitud.Paquete, solicitud.TotalAceptado, operador), ct))
                .ConvertirEnRespuestaHttp(guia => Results.Created($"/api/v1/envios/{guia.NumeroGuia}", guia));
}

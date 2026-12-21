using DOTNET_Admision_Envios.Api.Respuestas;
using DOTNET_Admision_Envios.Api.Seguridad;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using MediatR;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Comandos;

internal static class RegistrarEnvioEndpoint
{
    public static async Task<IResult> Manejar(
        RegistrarEnvioSolicitud solicitud, IUsuarioActual usuarioActual, ISender mediador,
        LinkGenerator enlaces, CancellationToken ct) =>
        (await mediador.Send(new RegistrarEnvioComando(
            solicitud.Remitente, solicitud.Destinatario, solicitud.Paquete, solicitud.TotalAceptado, usuarioActual.IdUsuario), ct))
            .ConvertirEnRespuestaHttp(guia => Results.Created(
                enlaces.GetPathByName(EnvioEndpoints.ConsultarEnvio, new { numeroGuia = guia.NumeroGuia }), guia));
}

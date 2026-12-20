using DOTNET_Seguridad.Api.Respuestas;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.CerrarSesion;
using MediatR;

namespace DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Comandos;

public static class CerrarSesionEndpoint
{
    public static async Task<IResult> Manejar(ISender mediador, CancellationToken cancelacion) =>
        (await mediador.Send(new CerrarSesionComando(), cancelacion)).ConvertirEnRespuestaHttp(_ => Results.NoContent());
}

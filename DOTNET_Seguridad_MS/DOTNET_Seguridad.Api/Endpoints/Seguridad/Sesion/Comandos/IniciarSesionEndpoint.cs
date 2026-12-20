using DOTNET_Seguridad.Api.Respuestas;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;
using MediatR;

namespace DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Comandos;

public static class IniciarSesionEndpoint
{
    public static async Task<IResult> Manejar(IniciarSesionComando comando, ISender mediador, CancellationToken cancelacion) =>
        (await mediador.Send(comando, cancelacion)).ConvertirEnRespuestaHttp();
}

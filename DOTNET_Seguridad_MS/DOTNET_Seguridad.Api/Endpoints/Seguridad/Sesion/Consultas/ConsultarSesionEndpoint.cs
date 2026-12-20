using DOTNET_Seguridad.Api.Respuestas;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;
using MediatR;

namespace DOTNET_Seguridad.Api.Endpoints.Seguridad.Sesion.Consultas;

public static class ConsultarSesionEndpoint
{
    public static async Task<IResult> Manejar(ISender mediador, CancellationToken cancelacion) =>
        (await mediador.Send(new ConsultarSesionConsulta(), cancelacion)).ConvertirEnRespuestaHttp();
}

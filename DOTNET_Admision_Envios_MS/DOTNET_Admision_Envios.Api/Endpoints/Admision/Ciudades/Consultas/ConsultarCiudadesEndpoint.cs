using DOTNET_Admision_Envios.Api.Respuestas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;
using MediatR;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Ciudades.Consultas;

internal static class ConsultarCiudadesEndpoint
{
    public static async Task<IResult> Manejar(ISender mediador, CancellationToken ct) =>
        (await mediador.Send(new ConsultarCiudadesConsulta(), ct)).ConvertirEnRespuestaHttp();
}

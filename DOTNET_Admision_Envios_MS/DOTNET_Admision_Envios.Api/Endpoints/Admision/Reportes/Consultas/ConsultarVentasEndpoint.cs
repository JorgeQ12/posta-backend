using DOTNET_Admision_Envios.Api.Respuestas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;
using MediatR;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Reportes.Consultas;

internal static class ConsultarVentasEndpoint
{
    public static async Task<IResult> Manejar(ISender mediador, CancellationToken ct,
        int pagina = 1, int tamano = 20, string? prefijoGuia = null) =>
        (await mediador.Send(new ConsultarVentasConsulta(pagina, tamano, prefijoGuia), ct)).ConvertirEnRespuestaHttp();
}

using DOTNET_Admision_Envios.Api.Respuestas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;
using MediatR;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Clientes.Consultas;

internal static class ConsultarClienteEndpoint
{
    public static async Task<IResult> Manejar(string tipoDocumento, string documento, ISender mediador, CancellationToken ct) =>
        (await mediador.Send(new ConsultarClienteConsulta(tipoDocumento, documento), ct)).ConvertirEnRespuestaHttp();
}

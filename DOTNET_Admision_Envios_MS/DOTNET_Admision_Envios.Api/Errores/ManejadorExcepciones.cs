using Microsoft.AspNetCore.Diagnostics;

namespace DOTNET_Admision_Envios.Api.Errores;

internal sealed class ManejadorExcepciones(ILogger<ManejadorExcepciones> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext contexto, Exception excepcion, CancellationToken cancelacion)
    {
        if (excepcion is BadHttpRequestException error)
        {
            await Results.Problem(statusCode: error.StatusCode, detail: "Revisa el formato de la solicitud.")
                .ExecuteAsync(contexto);
            return true;
        }

        logger.LogError(excepcion, "Falló la solicitud {IdSolicitud}", contexto.TraceIdentifier);
        await Results.Problem(statusCode: 500, detail: "No se pudo completar la operación.")
            .ExecuteAsync(contexto);
        return true;
    }
}

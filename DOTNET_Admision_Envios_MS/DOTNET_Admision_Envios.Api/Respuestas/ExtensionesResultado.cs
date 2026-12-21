using System.Text.Json;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;

namespace DOTNET_Admision_Envios.Api.Respuestas;

internal static class ExtensionesResultado
{
    public static IResult ConvertirEnRespuestaHttp<T>(this Resultado<T> resultado, Func<T, IResult>? alCompletar = null)
    {
        if (resultado.EsCorrecto)
            return alCompletar is null ? Results.Ok(resultado.Valor) : alCompletar(resultado.Valor);

        var error = resultado.Error;
        if (error.Tipo == TipoError.Validacion && error.Campos is not null)
        {
            var campos = error.Campos.ToDictionary(
                par => string.Join(".", par.Key.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName)),
                par => par.Value);
            return Results.ValidationProblem(campos, title: error.Titulo, detail: error.Detalle, extensions: error.Datos);
        }

        var estado = error.Tipo switch
        {
            TipoError.Validacion => StatusCodes.Status400BadRequest,
            TipoError.NoAutorizado => StatusCodes.Status401Unauthorized,
            TipoError.Prohibido => StatusCodes.Status403Forbidden,
            TipoError.NoEncontrado => StatusCodes.Status404NotFound,
            TipoError.Conflicto => StatusCodes.Status409Conflict,
            TipoError.ReglaDeNegocio => StatusCodes.Status422UnprocessableEntity,
            TipoError.NoDisponible => StatusCodes.Status503ServiceUnavailable,
            _ => throw new ArgumentOutOfRangeException(nameof(error.Tipo))
        };
        return Results.Problem(statusCode: estado, title: error.Titulo, detail: error.Detalle, extensions: error.Datos);
    }
}

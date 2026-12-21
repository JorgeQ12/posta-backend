using System.Text.Json;
using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;

namespace DOTNET_Tarifas_Envios.Api.Respuestas;

public static class ExtensionesResultado
{
    public static IResult ConvertirEnRespuestaHttp<T>(this Resultado<T> resultado)
    {
        if (resultado.EsCorrecto)
            return Results.Ok(resultado.Valor);

        var error = resultado.Error;
        if (error.Tipo == TipoError.Validacion && error.Campos is not null)
        {
            var campos = error.Campos.ToDictionary(
                par => string.Join(".", par.Key.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName)),
                par => par.Value);
            return Results.ValidationProblem(campos, title: error.Titulo, detail: error.Detalle);
        }

        var estado = error.Tipo switch
        {
            TipoError.Validacion => StatusCodes.Status400BadRequest,
            TipoError.Conflicto => StatusCodes.Status409Conflict,
            TipoError.ReglaDeNegocio => StatusCodes.Status422UnprocessableEntity,
            _ => throw new ArgumentOutOfRangeException(nameof(error.Tipo))
        };
        return Results.Problem(statusCode: estado, title: error.Titulo, detail: error.Detalle);
    }
}

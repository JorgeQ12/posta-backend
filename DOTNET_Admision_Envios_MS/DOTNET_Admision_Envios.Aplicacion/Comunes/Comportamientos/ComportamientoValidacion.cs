using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Comunes.Comportamientos;

public sealed class ComportamientoValidacion<TPeticion, TRespuesta>(IEnumerable<IValidator<TPeticion>> validadores)
    : IPipelineBehavior<TPeticion, TRespuesta>
    where TPeticion : notnull
    where TRespuesta : IResultado<TRespuesta>
{
    public async Task<TRespuesta> Handle(TPeticion peticion, RequestHandlerDelegate<TRespuesta> siguiente,
        CancellationToken cancelacion)
    {
        var errores = new List<ValidationFailure>();
        foreach (var validador in validadores)
        {
            var resultado = await validador.ValidateAsync(peticion, cancelacion);
            errores.AddRange(resultado.Errors);
        }

        if (errores.Count == 0)
            return await siguiente();

        var campos = errores.GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return TRespuesta.Invalido(campos);
    }
}

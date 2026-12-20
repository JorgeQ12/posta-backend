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
        var validacion = await ValidarAsync(peticion, cancelacion);
        return validacion.EsCorrecto ? await siguiente() : TRespuesta.Fallo(validacion.Error);
    }

    private async Task<Resultado<Unit>> ValidarAsync(TPeticion peticion, CancellationToken cancelacion)
    {
        var errores = new List<ValidationFailure>();
        foreach (var validador in validadores)
        {
            var resultado = await validador.ValidateAsync(peticion, cancelacion);
            errores.AddRange(resultado.Errors);
        }

        if (errores.Count == 0)
            return Resultado<Unit>.Correcto(Unit.Value);

        var campos = errores.GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return Resultado<Unit>.Invalido(campos);
    }
}

using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using FluentValidation;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;

public sealed class ActualizarTarifaVigenteValidador : AbstractValidator<ActualizarTarifaVigenteComando>
{
    public ActualizarTarifaVigenteValidador()
    {
        RuleFor(t => t.IdTarifa).GreaterThan(0).WithMessage("Indica la versión de la tarifa que consultaste.");
        RuleFor(t => t.PrecioBase).GreaterThan(0).WithMessage("El precio base debe ser mayor que cero.");
        RuleFor(t => t.KilosBase).GreaterThan(0).WithMessage("Los kilos base deben ser mayores que cero.");
        RuleFor(t => t.PrecioKiloExtra).GreaterThanOrEqualTo(0).WithMessage("El precio del kilo extra no puede ser negativo.");
        RuleFor(t => t.VolumenMaximo).GreaterThan(0).WithMessage("El volumen máximo debe ser mayor que cero.");
        RuleFor(t => t.ValorMaximo).GreaterThan(0).WithMessage("El valor máximo debe ser mayor que cero.");
        RuleFor(t => t.PorcentajeIva).InclusiveBetween(0m, 1m).WithMessage("El IVA debe estar entre 0 y 1.");
        RuleFor(t => t.Recargos).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Agrega al menos un rango de recargo.")
            .Must(rangos => rangos.All(r => r is not null && r.Tasa is >= 0 and <= 1))
            .WithMessage("Cada recargo debe tener una tasa entre 0 y 1.")
            .Must((tarifa, rangos) => CubrenValorDeclarado(rangos, tarifa.ValorMaximo))
            .WithMessage("Los rangos deben cubrir desde cero hasta el valor máximo sin vacíos ni cruces.");
    }

    private static bool CubrenValorDeclarado(IEnumerable<RecargoDto> rangos, decimal valorMaximo)
    {
        var limite = 0m;
        foreach (var rango in rangos.OrderBy(r => r.Desde))
        {
            if (rango.Desde != limite || rango.Hasta <= rango.Desde) return false;
            limite = rango.Hasta;
        }
        return limite == valorMaximo;
    }
}

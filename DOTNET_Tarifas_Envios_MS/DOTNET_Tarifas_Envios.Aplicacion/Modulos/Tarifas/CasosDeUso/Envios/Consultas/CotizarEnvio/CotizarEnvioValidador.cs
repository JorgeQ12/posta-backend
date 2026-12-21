using FluentValidation;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

public sealed class CotizarEnvioValidador : AbstractValidator<CotizarEnvioConsulta>
{
    public CotizarEnvioValidador()
    {
        RuleFor(p => p.Peso).GreaterThan(0).WithMessage("El peso debe ser mayor que cero.");
        RuleFor(p => p.Largo).GreaterThan(0).WithMessage("El largo debe ser mayor que cero.");
        RuleFor(p => p.Ancho).GreaterThan(0).WithMessage("El ancho debe ser mayor que cero.");
        RuleFor(p => p.Alto).GreaterThan(0).WithMessage("El alto debe ser mayor que cero.");
        RuleFor(p => p.ValorDeclarado)
            .GreaterThan(0).WithMessage("El valor declarado debe ser mayor que cero.")
            .Must(valor => valor == decimal.Truncate(valor)).WithMessage("Ingresa el valor declarado en pesos enteros.");
    }
}

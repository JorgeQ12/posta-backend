using FluentValidation;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

public sealed class CotizarEnvioValidador : AbstractValidator<CotizarEnvioConsulta>
{
    public CotizarEnvioValidador()
    {
        RuleFor(p => p.Peso).GreaterThan(0).WithName("Peso").WithMessage("El peso debe ser mayor que cero.");
        RuleFor(p => p.Largo).GreaterThan(0).WithName("Largo").WithMessage("El largo debe ser mayor que cero.");
        RuleFor(p => p.Ancho).GreaterThan(0).WithName("Ancho").WithMessage("El ancho debe ser mayor que cero.");
        RuleFor(p => p.Alto).GreaterThan(0).WithName("Alto").WithMessage("El alto debe ser mayor que cero.");
        RuleFor(p => p.ValorDeclarado).GreaterThan(0).WithName("Valor declarado").WithMessage("El valor declarado debe ser mayor que cero.");
    }
}

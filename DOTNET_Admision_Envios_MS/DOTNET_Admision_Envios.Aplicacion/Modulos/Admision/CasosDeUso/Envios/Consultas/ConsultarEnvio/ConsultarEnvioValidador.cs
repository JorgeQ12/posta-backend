using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using FluentValidation;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;

public sealed class ConsultarEnvioValidador : AbstractValidator<ConsultarEnvioConsulta>
{
    public ConsultarEnvioValidador() =>
        RuleFor(x => x.NumeroGuia).GreaterThanOrEqualTo(NumeroGuia.Inicial)
            .WithMessage($"Ingresa un número de guía a partir de {NumeroGuia.Inicial}.");
}

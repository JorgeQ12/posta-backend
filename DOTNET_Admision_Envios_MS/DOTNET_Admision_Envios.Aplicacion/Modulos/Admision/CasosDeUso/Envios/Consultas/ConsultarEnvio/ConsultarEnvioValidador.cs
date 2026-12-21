using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using FluentValidation;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;

public sealed class ConsultarEnvioValidador : AbstractValidator<ConsultarEnvioConsulta>
{
    public ConsultarEnvioValidador() =>
        RuleFor(x => x.NumeroGuia).Must(NumeroGuia.EsValido)
            .WithMessage($"Ingresa una guía entre {NumeroGuia.Inicial} y {NumeroGuia.Maximo}, sin ceros al inicio.");
}

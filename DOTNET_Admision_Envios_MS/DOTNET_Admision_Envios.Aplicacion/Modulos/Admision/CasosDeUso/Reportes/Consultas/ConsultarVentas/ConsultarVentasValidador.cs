using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using FluentValidation;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;

public sealed class ConsultarVentasValidador : AbstractValidator<ConsultarVentasConsulta>
{
    public ConsultarVentasValidador()
    {
        RuleFor(x => x.Pagina).GreaterThan(0).WithMessage("Selecciona una página a partir de la primera.");
        RuleFor(x => x.Tamano).GreaterThan(0).WithMessage("Indica cuántas ventas quieres ver por página. El mínimo es una.");
        RuleFor(x => x.PrefijoGuia).Must(prefijo => string.IsNullOrEmpty(prefijo) || NumeroGuia.EsPrefijoValido(prefijo))
            .WithMessage($"Escribe entre 3 y {NumeroGuia.LongitudMaxima} dígitos de la guía, sin ceros al inicio y dentro del rango permitido.");
    }
}

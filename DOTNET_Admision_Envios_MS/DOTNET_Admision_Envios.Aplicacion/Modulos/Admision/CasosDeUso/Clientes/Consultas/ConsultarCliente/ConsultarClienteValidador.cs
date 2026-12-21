using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using FluentValidation;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;

public sealed class ConsultarClienteValidador : AbstractValidator<ConsultarClienteConsulta>
{
    public ConsultarClienteValidador() =>
        RuleFor(x => x.Documento).Must((consulta, numero) => Cliente.DocumentoValido(consulta.TipoDocumento, numero))
            .WithMessage("Revisa el número para el tipo de documento seleccionado.");
}

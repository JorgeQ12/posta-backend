using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Validaciones;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using FluentValidation;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;

public sealed class RegistrarEnvioValidador : AbstractValidator<RegistrarEnvioComando>
{
    public RegistrarEnvioValidador()
    {
        RuleFor(x => x.Remitente).NotNull().WithMessage("Completa los datos del remitente.")
            .ChildRules(ValidarPersona);
        RuleFor(x => x.Destinatario).NotNull().WithMessage("Completa los datos del destinatario.")
            .ChildRules(ValidarPersona);
        RuleFor(x => x.TotalAceptado).GreaterThanOrEqualTo(0).WithMessage("Confirma un total mayor o igual a cero.");
        RuleFor(x => x.Paquete).NotNull().WithMessage("Completa los datos del paquete.").ChildRules(p =>
        {
            p.RuleFor(x => x.Peso).GreaterThan(0).WithMessage("Ingresa un peso mayor que cero.");
            p.RuleFor(x => x.Largo).GreaterThan(0).WithMessage("Ingresa un largo mayor que cero.");
            p.RuleFor(x => x.Ancho).GreaterThan(0).WithMessage("Ingresa un ancho mayor que cero.");
            p.RuleFor(x => x.Alto).GreaterThan(0).WithMessage("Ingresa un alto mayor que cero.");
            p.RuleFor(x => x.ValorDeclarado)
                .GreaterThan(0).WithMessage("Declara un valor mayor que cero.")
                .Must(valor => valor == decimal.Truncate(valor)).WithMessage("Ingresa el valor declarado en pesos enteros.");
        });
    }

    private static void ValidarPersona(InlineValidator<Dtos.Persona> reglas)
    {
        reglas.RuleFor(p => p.TipoDocumento).Must(tipo => tipo is "CC" or "CE" or "NIT" or "Pasaporte")
            .WithMessage("Selecciona un tipo de documento válido.");
        reglas.RuleFor(p => p.Documento).Must((p, numero) => Cliente.DocumentoValido(p.TipoDocumento, numero))
            .WithMessage("Revisa el número para el tipo de documento seleccionado.");
        reglas.RuleFor(p => p.PrimerNombre).Must(DatosDeContacto.NombreValido).WithMessage("Escribe tu primer nombre solo con letras.");
        reglas.RuleFor(p => p.SegundoNombre).Must(DatosDeContacto.NombreOpcionalValido).WithMessage("Usa solo letras en el segundo nombre.");
        reglas.RuleFor(p => p.PrimerApellido).Must(DatosDeContacto.NombreValido).WithMessage("Escribe tu primer apellido solo con letras.");
        reglas.RuleFor(p => p.SegundoApellido).Must(DatosDeContacto.NombreOpcionalValido).WithMessage("Usa solo letras en el segundo apellido.");
        reglas.RuleFor(p => p.Telefono).Must(DatosDeContacto.TelefonoValido).WithMessage("Escribe solo dígitos en el teléfono.");
        reglas.RuleFor(p => p.IdCiudad).NotEmpty().WithMessage("Selecciona una ciudad del catálogo.");
        reglas.RuleFor(p => p.Direccion).Must(DatosDeContacto.DireccionValida)
            .WithMessage($"Escribe una dirección válida de hasta {DatosDeContacto.LongitudMaximaDireccion} caracteres.");
    }
}

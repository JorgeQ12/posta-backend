using FluentValidation;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;

public sealed class IniciarSesionValidador : AbstractValidator<IniciarSesionComando>
{
    public IniciarSesionValidador()
    {
        RuleFor(x => x.Usuario).NotEmpty().WithMessage("Ingresa el usuario.");
        RuleFor(x => x.Clave).NotEmpty().WithMessage("Ingresa la contraseña.");
    }
}

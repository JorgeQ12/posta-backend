using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;

public sealed class CredencialUsuarioDto(Guid idUsuario, string nombreUsuario, string hashClave, RolUsuario rol)
{
    public Guid IdUsuario { get; } = idUsuario;
    public string NombreUsuario { get; } = nombreUsuario;
    public string HashClave { get; } = hashClave;
    public RolUsuario Rol { get; } = rol;
}

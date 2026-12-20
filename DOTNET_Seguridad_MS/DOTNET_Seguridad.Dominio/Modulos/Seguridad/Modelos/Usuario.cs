using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;

namespace DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;

public sealed class Usuario
{
    public Guid IdUsuario { get; private set; } = Guid.NewGuid();
    public string NombreUsuario { get; private set; }
    public string HashClave { get; private set; }
    public RolUsuario Rol { get; private set; }
    public DateTimeOffset FechaCreacion { get; private set; }
    public DateTimeOffset? FechaActualizacion { get; private set; }

    public Usuario(string nombreUsuario, string hashClave, RolUsuario rol = RolUsuario.Consulta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreUsuario);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashClave);
        if (!Enum.IsDefined(rol))
            throw new ArgumentOutOfRangeException(nameof(rol));

        NombreUsuario = nombreUsuario.Trim();
        HashClave = hashClave;
        Rol = rol;
    }
}

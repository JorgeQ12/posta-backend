using Ardalis.Specification;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Especificaciones.Sesion;

public sealed class UsuarioPorNombreEspecificacion : Specification<Usuario>
{
    public UsuarioPorNombreEspecificacion(string nombre)
    {
        Query.Where(usuario => usuario.NombreUsuario == nombre);
    }
}

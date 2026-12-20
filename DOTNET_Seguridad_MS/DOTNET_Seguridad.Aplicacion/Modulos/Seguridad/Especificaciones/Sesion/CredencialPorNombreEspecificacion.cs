using Ardalis.Specification;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Especificaciones.Sesion;

public sealed class CredencialPorNombreEspecificacion : SingleResultSpecification<Usuario, CredencialUsuarioDto>
{
    public CredencialPorNombreEspecificacion(string nombre)
    {
        Query.Where(usuario => usuario.NombreUsuario == nombre)
            .Select(usuario => new CredencialUsuarioDto(
                usuario.IdUsuario, usuario.NombreUsuario, usuario.HashClave, usuario.Rol));
    }
}

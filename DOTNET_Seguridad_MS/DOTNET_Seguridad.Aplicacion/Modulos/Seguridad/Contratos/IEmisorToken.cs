using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;

public interface IEmisorToken
{
    TokenSesionDto Emitir(Guid idUsuario, string nombreUsuario, RolUsuario rol);
}

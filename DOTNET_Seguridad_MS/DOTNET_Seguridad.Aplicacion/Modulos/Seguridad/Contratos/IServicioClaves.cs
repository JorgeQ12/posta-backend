using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;

public interface IServicioClaves
{
    string GenerarHash(string nombreUsuario, string clave);
    bool EsValida(CredencialUsuarioDto? usuario, string clave);
}

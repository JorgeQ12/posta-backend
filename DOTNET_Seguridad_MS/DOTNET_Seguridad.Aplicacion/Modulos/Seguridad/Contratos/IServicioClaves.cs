using System.Diagnostics.CodeAnalysis;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;

public interface IServicioClaves
{
    string GenerarHash(string nombreUsuario, string clave);
    bool EsValida([NotNullWhen(true)] CredencialUsuarioDto? usuario, string clave);
}

using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using Microsoft.AspNetCore.Identity;

namespace DOTNET_Seguridad.Autenticacion.Claves;

internal sealed class ServicioClaves(IPasswordHasher<string> hasher) : IServicioClaves
{
    // También se verifica un hash cuando la cuenta no existe.
    private readonly string _hashAlterno = hasher.HashPassword(string.Empty, Guid.NewGuid().ToString());

    public string GenerarHash(string nombreUsuario, string clave) => hasher.HashPassword(nombreUsuario, clave);

    public bool EsValida(CredencialUsuarioDto? usuario, string clave)
    {
        var resultado = hasher.VerifyHashedPassword(
            usuario?.NombreUsuario ?? string.Empty, usuario?.HashClave ?? _hashAlterno, clave);

        return usuario is not null && resultado != PasswordVerificationResult.Failed;
    }
}

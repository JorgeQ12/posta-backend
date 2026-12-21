using System.Diagnostics.CodeAnalysis;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using Microsoft.AspNetCore.Identity;

namespace DOTNET_Seguridad.Autenticacion.Claves;

internal sealed class ServicioClaves(IPasswordHasher<string> hasher) : IServicioClaves
{
    // El hash alterno reduce la diferencia de tiempo al verificar usuarios inexistentes.
    private readonly string _hashAlterno = hasher.HashPassword(string.Empty, Guid.NewGuid().ToString());

    public string GenerarHash(string nombreUsuario, string clave) => hasher.HashPassword(nombreUsuario, clave);

    public bool EsValida([NotNullWhen(true)] CredencialUsuarioDto? usuario, string clave)
    {
        var resultado = hasher.VerifyHashedPassword(
            usuario?.NombreUsuario ?? string.Empty, usuario?.HashClave ?? _hashAlterno, clave);

        return usuario is not null && resultado != PasswordVerificationResult.Failed;
    }
}

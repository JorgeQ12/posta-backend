using System.Security.Cryptography;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Autenticacion.Opciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Autorizacion;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DOTNET_Seguridad.Autenticacion.Tokens;

internal sealed class EmisorToken : IEmisorToken, IDisposable
{
    private readonly RSA _clave = RSA.Create();
    private readonly SigningCredentials _firma;
    private readonly string _emisor;
    private readonly TimeSpan _duracion;
    private readonly JsonWebTokenHandler _generador = new();

    public EmisorToken(OpcionesJwt opciones)
    {
        _clave.ImportFromPem(File.ReadAllText(opciones.ClavePrivada));
        _firma = new SigningCredentials(new RsaSecurityKey(_clave), SecurityAlgorithms.RsaSha256);
        _emisor = opciones.Emisor;
        _duracion = TimeSpan.FromMinutes(opciones.DuracionMinutos);
    }

    public TokenSesionDto Emitir(Guid idUsuario, string nombreUsuario, RolUsuario rol)
    {
        var permisos = Permisos.Para(rol);
        var nombreRol = rol.ToString();
        var ahora = DateTimeOffset.UtcNow;
        // El JWT y la cookie deben vencer en el mismo segundo.
        var vence = DateTimeOffset.FromUnixTimeSeconds(ahora.Add(_duracion).ToUnixTimeSeconds());
        var token = _generador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _emisor,
            Audiences = { "seguridad", "admision", "tarifas" },
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = idUsuario.ToString(),
                [JwtRegisteredClaimNames.Name] = nombreUsuario,
                ["rol"] = nombreRol,
                ["permiso"] = permisos,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            },
            IssuedAt = ahora.UtcDateTime,
            NotBefore = ahora.UtcDateTime,
            Expires = vence.UtcDateTime,
            SigningCredentials = _firma
        });

        return new TokenSesionDto(token, vence.UtcDateTime, nombreRol, permisos);
    }

    public void Dispose() => _clave.Dispose();
}

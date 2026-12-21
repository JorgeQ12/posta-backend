using System.Security.Claims;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;

namespace DOTNET_Seguridad.Api.Seguridad;

internal sealed class SesionNavegador(IHttpContextAccessor acceso) : ISesionActual
{
    private HttpContext Contexto => acceso.HttpContext ?? throw new InvalidOperationException("Falta la solicitud de sesión.");

    public void Iniciar(TokenSesionDto token)
    {
        var opciones = OpcionesCookie();
        opciones.Expires = token.ExpiraEnUtc;
        Contexto.Response.Cookies.Append(SeguridadApi.CookieSesion, token.Valor, opciones);
    }

    public ConsultarSesionRespuesta? Consultar()
    {
        var usuario = Contexto.User;
        if (usuario.Identity?.Name is not string nombre ||
            usuario.FindFirstValue("rol") is not string rol ||
            !long.TryParse(usuario.FindFirstValue("exp"), out var expira))
            return null;

        var permisos = usuario.FindAll("permiso").Select(p => p.Value).ToArray();
        return new ConsultarSesionRespuesta(nombre, DateTimeOffset.FromUnixTimeSeconds(expira).UtcDateTime, rol, permisos);
    }

    public void Cerrar()
    {
        var opciones = OpcionesCookie();
        opciones.MaxAge = TimeSpan.Zero;
        Contexto.Response.Cookies.Append(SeguridadApi.CookieSesion, string.Empty, opciones);
    }

    private static CookieOptions OpcionesCookie() => new()
    {
        Path = "/",
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict
    };
}

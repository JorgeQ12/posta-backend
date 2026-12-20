using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Errores;

internal static class ErroresInicioSesion
{
    public static readonly Error CredencialesInvalidas =
        new(TipoError.NoAutorizado, "Acceso denegado", "Revisa tu usuario y contraseña.");
}

using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion.Errores;

internal static class ErroresConsultaSesion
{
    public static readonly Error SesionInvalida =
        new(TipoError.NoAutorizado, "Sesión no válida", "Inicia sesión para continuar.");
}

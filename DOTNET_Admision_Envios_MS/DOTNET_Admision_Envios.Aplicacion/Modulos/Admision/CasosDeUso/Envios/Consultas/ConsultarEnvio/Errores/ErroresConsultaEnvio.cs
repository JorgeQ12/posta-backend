using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio.Errores;

internal static class ErroresConsultaEnvio
{
    public static Error GuiaNoEncontrada => new(TipoError.NoEncontrado, "Guía no encontrada",
        "Revisa el número de guía e inténtalo de nuevo.");
}

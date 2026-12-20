using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Validaciones;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio.Errores;

internal static class CotizarEnvioErrores
{
    internal static Error LimiteSuperado(PaqueteNoAdmitidoException error) =>
        new(TipoError.ReglaDeNegocio, error.Titulo, $"{error.Message} Revisa los datos del paquete.");

    internal static Error FueraDeRango =>
        new(TipoError.Validacion, "Datos incorrectos", "Revisa el peso y las medidas del paquete.");
}

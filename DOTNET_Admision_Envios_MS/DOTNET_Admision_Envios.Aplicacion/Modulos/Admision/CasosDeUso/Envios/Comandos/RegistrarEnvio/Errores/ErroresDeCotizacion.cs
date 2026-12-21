using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Errores;

public static class ErroresDeCotizacion
{
    public static Error PrecioActualizado(CobroRespuesta cobro) => new(TipoError.Conflicto, "Cambió el precio del envío",
        "Confirma el nuevo valor con el cliente antes de registrar la venta.",
        Datos: new Dictionary<string, object?> { ["cotizacion"] = cobro });

    public static Error DatosInvalidos(string? motivo) => new(TipoError.Validacion, "Datos incorrectos",
        motivo ?? "Revisa el peso, las medidas y el valor declarado del paquete.");

    public static Error PaqueteNoAdmitido(string? motivo) => new(TipoError.ReglaDeNegocio, "Paquete no admitido",
        motivo ?? "Revisa el volumen y el valor declarado del paquete.");

    public static Error NoDisponible => new(TipoError.NoDisponible, "Cotización no disponible",
        "No se pudo confirmar el precio. Inténtalo más tarde.");

    public static Error SesionVencida => new(TipoError.NoAutorizado, "Sesión no válida", "Inicia sesión para continuar.");

    public static Error SinPermiso => new(TipoError.Prohibido, "Acceso denegado", "Solicita acceso a la cotización de envíos.");
}

using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Errores;

internal static class ErroresRegistroEnvio
{
    public static Error VentaSimultanea => new(TipoError.Conflicto, "Venta sin confirmar",
        "Otra venta se registró al mismo tiempo. Revisa el reporte de ventas antes de volver a confirmar.");

    public static Error CiudadDesconocida(string campo) => new(TipoError.Validacion, "Ciudad no válida",
        "Revisa las ciudades de origen y destino.", new Dictionary<string, string[]> { [campo] = ["Selecciona una ciudad del catálogo."] });
}

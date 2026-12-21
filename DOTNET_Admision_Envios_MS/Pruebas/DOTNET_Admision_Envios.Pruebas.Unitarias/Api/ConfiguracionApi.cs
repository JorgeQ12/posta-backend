using DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Api;

// Los métodos de composición son internos. Limitamos la reflexión a obtener sus delegados.
internal static class ConfiguracionApi
{
    public static readonly Action<IServiceCollection, IConfiguration> Seguridad =
        Metodo<Action<IServiceCollection, IConfiguration>>("Seguridad.SeguridadApi", "AgregarSeguridadApi");

    public static readonly Action<WebApplication> UsarSeguridad =
        Metodo<Action<WebApplication>>("Seguridad.SeguridadApi", "UsarSeguridadApi");

    public static readonly Action<WebApplication> UsarErrores =
        Metodo<Action<WebApplication>>("Errores.ManejoErrores", "UsarManejoErrores");

    private static T Metodo<T>(string clase, string nombre) where T : Delegate =>
        typeof(EnvioEndpoints).Assembly.GetType("DOTNET_Admision_Envios.Api." + clase, true)!
            .GetMethod(nombre)!.CreateDelegate<T>();
}

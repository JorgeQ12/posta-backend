using DOTNET_Tarifas_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Tarifas_Envios.Persistencia.Inicializacion;

public static class InicializadorBaseDatos
{
    public static async Task InicializarBaseDatosAsync(this IServiceProvider servicios)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var proveedor = alcance.ServiceProvider;
        var contexto = proveedor.GetRequiredService<ContextoEscritura>();
        await contexto.Database.MigrateAsync();
        await proveedor.GetRequiredService<DatosIniciales>().CargarAsync();
    }
}

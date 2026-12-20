using DOTNET_Admision_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Persistencia.Inicializacion;

public static class InicializadorBaseDatos
{
    public static async Task InicializarBaseDatosAsync(this IServiceProvider servicios)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var bd = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
        await bd.Database.MigrateAsync();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().InsertarFaltantesAsync();
    }
}

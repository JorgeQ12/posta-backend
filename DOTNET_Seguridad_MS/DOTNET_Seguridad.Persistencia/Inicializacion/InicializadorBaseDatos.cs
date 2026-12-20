using DOTNET_Seguridad.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Seguridad.Persistencia.Inicializacion;

public static class InicializadorBaseDatos
{
    public static async Task InicializarBaseDatosAsync(this IServiceProvider servicios)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
        await contexto.Database.MigrateAsync();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().CrearUsuariosAsync();
    }
}

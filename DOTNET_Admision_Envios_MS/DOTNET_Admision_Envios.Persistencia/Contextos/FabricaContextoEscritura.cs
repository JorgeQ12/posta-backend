using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DOTNET_Admision_Envios.Persistencia.Contextos;

// Permite generar migraciones sin iniciar el servidor ni configurar credenciales de sesión.
public sealed class FabricaContextoEscritura : IDesignTimeDbContextFactory<ContextoEscritura>
{
    public ContextoEscritura CreateDbContext(string[] args)
    {
        var escritura = Environment.GetEnvironmentVariable("ConnectionStrings__Escritura");
        if (string.IsNullOrWhiteSpace(escritura))
            throw new InvalidOperationException("Configura ConnectionStrings__Escritura para las migraciones.");

        var opciones = new DbContextOptionsBuilder<ContextoEscritura>();
        opciones.UseNpgsql(escritura,
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", ContextoEscritura.Esquema));
        return new ContextoEscritura(opciones.Options);
    }
}

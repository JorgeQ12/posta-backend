using Microsoft.EntityFrameworkCore;

namespace DOTNET_Admision_Envios.Persistencia.Contextos;

public sealed class ContextoLectura(DbContextOptions<ContextoLectura> opciones) : ContextoBase(opciones)
{
    protected override void OnConfiguring(DbContextOptionsBuilder opciones) =>
        opciones.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("El contexto de lectura no permite guardar cambios.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("El contexto de lectura no permite guardar cambios.");
}

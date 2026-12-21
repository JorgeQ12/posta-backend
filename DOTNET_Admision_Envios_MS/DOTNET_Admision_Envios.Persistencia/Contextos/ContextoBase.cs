using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using Microsoft.EntityFrameworkCore;

namespace DOTNET_Admision_Envios.Persistencia.Contextos;

public abstract class ContextoBase(DbContextOptions opciones) : DbContext(opciones)
{
    public const string Esquema = "admision";
    public DbSet<Envio> Guias => Set<Envio>();
    public DbSet<HistorialCliente> HistorialCliente => Set<HistorialCliente>();
    public DbSet<Ciudad> Ciudades => Set<Ciudad>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasDefaultSchema(Esquema);
        modelo.ApplyConfigurationsFromAssembly(typeof(ContextoBase).Assembly);

        foreach (var entidad in modelo.Model.GetEntityTypes())
        {
            entidad.FindProperty("FechaCreacion")?.SetDefaultValueSql("CURRENT_TIMESTAMP");
            if (entidad.FindProperty("FechaActualizacion") is { } fecha)
                fecha.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate;
        }
    }
}

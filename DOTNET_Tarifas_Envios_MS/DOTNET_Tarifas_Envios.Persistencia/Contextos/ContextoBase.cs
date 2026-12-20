using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using Microsoft.EntityFrameworkCore;

namespace DOTNET_Tarifas_Envios.Persistencia.Contextos;

public abstract class ContextoBase(DbContextOptions opciones) : DbContext(opciones)
{
    public DbSet<Tarifa> Tarifas => Set<Tarifa>();
    public DbSet<Recargo> Recargos => Set<Recargo>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasDefaultSchema("tarifas");
        modelo.ApplyConfigurationsFromAssembly(typeof(ContextoBase).Assembly);
    }
}

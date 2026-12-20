using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using DOTNET_Seguridad.Persistencia.Mapeos;
using Microsoft.EntityFrameworkCore;

namespace DOTNET_Seguridad.Persistencia.Contextos;

public abstract class ContextoBase(DbContextOptions opciones) : DbContext(opciones)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasDefaultSchema("seguridad");
        modelo.ApplyConfiguration(new MapeoUsuario());
    }
}

using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Seguridad.Persistencia.Mapeos;

internal sealed class MapeoUsuario : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> usuario)
    {
        usuario.ToTable("Usuarios");
        usuario.HasKey(x => x.IdUsuario);
        usuario.Property(x => x.IdUsuario).ValueGeneratedNever();
        usuario.Property(x => x.NombreUsuario).HasColumnName("Usuario");
        usuario.Property(x => x.Rol).HasConversion<string>().IsRequired();
        usuario.HasIndex(x => x.NombreUsuario).IsUnique();
        usuario.Property(x => x.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
        usuario.Property(x => x.FechaActualizacion).ValueGeneratedOnAddOrUpdate();
    }
}

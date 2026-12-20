using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Tarifas_Envios.Persistencia.Mapeos;

internal sealed class MapeoRecargo : IEntityTypeConfiguration<Recargo>
{
    public void Configure(EntityTypeBuilder<Recargo> entidad)
    {
        entidad.ToTable("Recargos", tabla =>
            tabla.HasCheckConstraint("CK_Recargos_Rango", """ "Desde" >= 0 AND "Hasta" > "Desde" AND "Tasa" >= 0 """));
        entidad.HasKey(r => r.IdRecargo);
        entidad.Property(r => r.IdRecargo).UseIdentityByDefaultColumn().HasIdentityOptions(startValue: 6);
        entidad.HasIndex(r => new { r.IdTarifa, r.Desde }).IsUnique();
        entidad.Property(r => r.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entidad.Property(r => r.FechaActualizacion).ValueGeneratedOnAddOrUpdate();
    }
}

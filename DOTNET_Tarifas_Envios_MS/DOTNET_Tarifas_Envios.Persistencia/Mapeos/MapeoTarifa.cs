using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Tarifas_Envios.Persistencia.Mapeos;

internal sealed class MapeoTarifa : IEntityTypeConfiguration<Tarifa>
{
    public void Configure(EntityTypeBuilder<Tarifa> entidad)
    {
        entidad.ToTable("Tarifas", tabla =>
        {
            tabla.HasCheckConstraint("CK_Tarifas_Precios", """ "PrecioBase" >= 0 AND "PrecioKiloExtra" >= 0 AND "PorcentajeIva" >= 0 """);
            tabla.HasCheckConstraint("CK_Tarifas_Limites", """ "KilosBase" > 0 AND "VolumenMaximo" > 0 AND "ValorMaximo" > 0 """);
        });
        entidad.HasKey(t => t.IdTarifa);
        entidad.Property(t => t.IdTarifa).UseIdentityByDefaultColumn().HasIdentityOptions(startValue: 2);
        entidad.Property(t => t.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entidad.Property(t => t.FechaActualizacion).ValueGeneratedOnAddOrUpdate();

        entidad.HasMany(t => t.Recargos).WithOne().HasForeignKey(r => r.IdTarifa)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

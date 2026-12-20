using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Admision_Envios.Persistencia.Mapeos;

internal sealed class MapeoConsecutivo : IEntityTypeConfiguration<Consecutivo>
{
    public void Configure(EntityTypeBuilder<Consecutivo> entidad)
    {
        entidad.ToTable("Consecutivos");
        entidad.HasKey(c => c.IdConsecutivo);
        entidad.HasIndex(c => c.TipoDocumento).IsUnique();
    }
}

using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Admision_Envios.Persistencia.Mapeos;

internal sealed class MapeoCiudad : IEntityTypeConfiguration<Ciudad>
{
    public void Configure(EntityTypeBuilder<Ciudad> entidad)
    {
        entidad.ToTable("Ciudades");
        entidad.HasKey(c => c.IdCiudad);
    }
}

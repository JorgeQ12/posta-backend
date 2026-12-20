using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Admision_Envios.Persistencia.Mapeos;

internal sealed class MapeoHistorialCliente : IEntityTypeConfiguration<HistorialCliente>
{
    public void Configure(EntityTypeBuilder<HistorialCliente> entidad)
    {
        entidad.ToTable("HistorialCliente");
        entidad.HasKey(h => h.IdHistorial);
        entidad.HasOne(h => h.Cliente).WithMany().HasForeignKey(h => h.IdCliente).OnDelete(DeleteBehavior.Restrict);
        entidad.HasOne<Ciudad>().WithMany().HasForeignKey(h => h.IdCiudad).OnDelete(DeleteBehavior.Restrict);
    }
}

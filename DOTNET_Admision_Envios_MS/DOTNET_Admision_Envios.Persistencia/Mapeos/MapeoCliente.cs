using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Admision_Envios.Persistencia.Mapeos;

internal sealed class MapeoCliente : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> entidad)
    {
        entidad.ToTable("Clientes");
        entidad.HasKey(c => c.IdCliente);
        entidad.HasIndex(c => new { c.TipoDocumento, c.Documento }).IsUnique();
    }
}

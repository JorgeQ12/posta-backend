using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DOTNET_Admision_Envios.Persistencia.Mapeos;

internal sealed class MapeoEnvio : IEntityTypeConfiguration<Envio>
{
    public void Configure(EntityTypeBuilder<Envio> entidad)
    {
        entidad.ToTable("Guias");
        entidad.HasKey(g => g.NumeroGuia);
        entidad.Property(g => g.NumeroGuia).HasConversion(n => n.Valor, n => new NumeroGuia(n)).ValueGeneratedNever();
        entidad.HasOne(g => g.Remitente).WithMany().HasForeignKey(g => g.IdRemitente).OnDelete(DeleteBehavior.Restrict);
        entidad.HasOne(g => g.Destinatario).WithMany().HasForeignKey(g => g.IdDestinatario).OnDelete(DeleteBehavior.Restrict);

        entidad.OwnsOne(g => g.Paquete, paquete =>
        {
            paquete.Property(p => p.Peso).HasColumnName("Peso");
            paquete.Property(p => p.Largo).HasColumnName("Largo");
            paquete.Property(p => p.Ancho).HasColumnName("Ancho");
            paquete.Property(p => p.Alto).HasColumnName("Alto");
            paquete.Property(p => p.ValorDeclarado).HasColumnName("ValorDeclarado");
        });
        entidad.Navigation(g => g.Paquete).IsRequired();

        entidad.OwnsOne(g => g.Cobro, cobro =>
        {
            cobro.ToTable("DetalleCobro");
            cobro.WithOwner().HasForeignKey("NumeroGuia");
            cobro.HasKey("NumeroGuia");
        });
        entidad.Navigation(g => g.Cobro).IsRequired();
    }
}

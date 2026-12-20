using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas.Dtos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Reportes;

public sealed class VentasPorPagina : Specification<Envio, Venta>
{
    public VentasPorPagina(int inicio, int cantidad)
    {
        Query.OrderByDescending(e => e.NumeroGuia).Skip(inicio).Take(cantidad);
        Query.Select(e => new Venta(e.NumeroGuia.Valor, e.FechaCreacion,
            new Ubicacion(e.Remitente.NombreCiudad, e.Remitente.Direccion),
            new Ubicacion(e.Destinatario.NombreCiudad, e.Destinatario.Direccion),
            e.Paquete.Peso, e.Paquete.ValorDeclarado));
    }
}

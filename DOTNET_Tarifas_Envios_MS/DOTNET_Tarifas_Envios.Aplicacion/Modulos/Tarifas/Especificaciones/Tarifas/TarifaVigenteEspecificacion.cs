using Ardalis.Specification;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;

public sealed class TarifaVigenteEspecificacion : Specification<Tarifa, TarifaVigenteDto>
{
    public TarifaVigenteEspecificacion()
    {
        Query.OrderByDescending(t => t.IdTarifa);
        Query.Select(t => new TarifaVigenteDto(
            t.IdTarifa, t.PrecioBase, t.KilosBase, t.PrecioKiloExtra, t.VolumenMaximo,
            t.ValorMaximo, t.PorcentajeIva,
            t.Recargos.OrderBy(r => r.Desde).Select(r => new RecargoDto(r.Desde, r.Hasta, r.Tasa)).ToList()));
    }
}

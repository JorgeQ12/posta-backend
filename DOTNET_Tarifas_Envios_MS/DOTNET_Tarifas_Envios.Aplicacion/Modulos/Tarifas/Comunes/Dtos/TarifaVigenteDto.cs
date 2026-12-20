using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;

public sealed record TarifaVigenteDto(
    int IdTarifa,
    decimal PrecioBase,
    decimal KilosBase,
    decimal PrecioKiloExtra,
    decimal VolumenMaximo,
    decimal ValorMaximo,
    decimal PorcentajeIva,
    IReadOnlyList<RecargoDto> Recargos)
{
    internal Tarifa ComoTarifa() =>
        new(IdTarifa, PrecioBase, KilosBase, PrecioKiloExtra, VolumenMaximo, ValorMaximo, PorcentajeIva,
            Recargos.Select(r => new Recargo(IdTarifa, r.Desde, r.Hasta, r.Tasa)));
}

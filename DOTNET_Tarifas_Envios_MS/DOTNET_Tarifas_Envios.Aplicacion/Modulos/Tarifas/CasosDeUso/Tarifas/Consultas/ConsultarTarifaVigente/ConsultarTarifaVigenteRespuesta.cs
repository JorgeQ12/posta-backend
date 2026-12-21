using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;

public sealed record ConsultarTarifaVigenteRespuesta(
    int IdTarifa,
    decimal PrecioBase,
    decimal KilosBase,
    decimal PrecioKiloExtra,
    decimal VolumenMaximo,
    decimal ValorMaximo,
    decimal PorcentajeIva,
    IReadOnlyList<RecargoDto> Recargos);

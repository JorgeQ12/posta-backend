using System.Text.Json.Serialization;
using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;

public sealed record ActualizarTarifaVigenteComando(
    int IdTarifa,
    decimal PrecioBase,
    decimal KilosBase,
    [property: JsonRequired] decimal PrecioKiloExtra,
    decimal VolumenMaximo,
    decimal ValorMaximo,
    [property: JsonRequired] decimal PorcentajeIva,
    IReadOnlyList<RecargoDto> Recargos) : IRequest<Resultado<TarifaVigenteDto>>;

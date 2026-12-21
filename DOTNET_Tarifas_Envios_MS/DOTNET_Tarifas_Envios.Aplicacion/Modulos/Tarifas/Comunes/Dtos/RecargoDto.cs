using System.Text.Json.Serialization;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;

public sealed record RecargoDto(
    [property: JsonRequired] decimal Desde,
    [property: JsonRequired] decimal Hasta,
    [property: JsonRequired] decimal Tasa);

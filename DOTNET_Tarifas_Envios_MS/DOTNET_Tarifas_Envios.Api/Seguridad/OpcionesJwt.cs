namespace DOTNET_Tarifas_Envios.Api.Seguridad;

internal sealed class OpcionesJwt
{
    public string Emisor { get; init; } = "DOTNET_Seguridad_MS";
    public string ClavePublica { get; init; } = string.Empty;
}

namespace DOTNET_Seguridad.Autenticacion.Opciones;

public sealed class OpcionesJwt
{
    public string ClavePrivada { get; init; } = string.Empty;
    public string ClavePublica { get; init; } = string.Empty;
    public string Emisor { get; init; } = "DOTNET_Seguridad_MS";
    public int DuracionMinutos { get; init; } = 15;
}

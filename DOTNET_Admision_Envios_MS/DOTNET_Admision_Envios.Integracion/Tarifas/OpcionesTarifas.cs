namespace DOTNET_Admision_Envios.Integracion.Tarifas;

internal sealed class OpcionesTarifas
{
    public Uri? Url { get; init; }
    public TimeSpan TiempoEspera { get; init; } = TimeSpan.FromSeconds(5);
    public int ConexionesMaximas { get; init; } = 32;
}

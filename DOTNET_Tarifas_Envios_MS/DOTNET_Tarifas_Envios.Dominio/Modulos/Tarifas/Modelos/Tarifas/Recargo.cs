namespace DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

public sealed class Recargo
{
    public int IdRecargo { get; private set; }
    public int IdTarifa { get; private set; }
    public decimal Desde { get; private set; }
    public decimal Hasta { get; private set; }
    public decimal Tasa { get; private set; }
    public DateTimeOffset FechaCreacion { get; private set; }
    public DateTimeOffset? FechaActualizacion { get; private set; }

    private Recargo() { }

    public Recargo(int idTarifa, decimal desde, decimal hasta, decimal tasa, int idRecargo = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idTarifa);
        ArgumentOutOfRangeException.ThrowIfNegative(idRecargo);
        ArgumentOutOfRangeException.ThrowIfNegative(desde);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(hasta, desde);
        ArgumentOutOfRangeException.ThrowIfNegative(tasa);

        IdTarifa = idTarifa;
        IdRecargo = idRecargo;
        Desde = desde;
        Hasta = hasta;
        Tasa = tasa;
    }

    internal bool Contiene(decimal valorDeclarado) => Desde < valorDeclarado && valorDeclarado <= Hasta;
}

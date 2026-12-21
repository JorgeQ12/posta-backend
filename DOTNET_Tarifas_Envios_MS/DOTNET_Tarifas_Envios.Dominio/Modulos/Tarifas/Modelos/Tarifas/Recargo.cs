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
        : this(desde, hasta, tasa)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idTarifa);
        ArgumentOutOfRangeException.ThrowIfNegative(idRecargo);
        IdTarifa = idTarifa;
        IdRecargo = idRecargo;
    }

    internal Recargo(decimal desde, decimal hasta, decimal tasa)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(desde);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(hasta, desde);
        ArgumentOutOfRangeException.ThrowIfNegative(tasa);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tasa, 1m);

        Desde = desde;
        Hasta = hasta;
        Tasa = tasa;
    }

    internal bool Contiene(decimal valorDeclarado) => Desde < valorDeclarado && valorDeclarado <= Hasta;
}

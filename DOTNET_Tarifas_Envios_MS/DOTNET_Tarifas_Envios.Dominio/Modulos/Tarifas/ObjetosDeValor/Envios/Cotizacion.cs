using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.ObjetosDeValor.Envios;

public sealed record Cotizacion
{
    public int IdTarifa { get; }
    public decimal PrecioBase { get; }
    public decimal KilosBase { get; }
    public decimal PrecioKiloExtra { get; }
    public decimal Volumen { get; }
    public decimal Flete { get; }
    public decimal TasaRecargo { get; }
    public decimal Recargo { get; }
    public decimal Subtotal => Flete + Recargo;
    public decimal PorcentajeIva { get; }
    public decimal Iva { get; }
    public decimal Total => Subtotal + Iva;

    internal Cotizacion(Tarifa tarifa, decimal volumen, decimal flete, decimal tasaRecargo, decimal recargo, decimal iva)
    {
        IdTarifa = tarifa.IdTarifa;
        PrecioBase = tarifa.PrecioBase;
        KilosBase = tarifa.KilosBase;
        PrecioKiloExtra = tarifa.PrecioKiloExtra;
        PorcentajeIva = tarifa.PorcentajeIva;
        Volumen = volumen;
        Flete = flete;
        TasaRecargo = tasaRecargo;
        Recargo = recargo;
        Iva = iva;
    }
}

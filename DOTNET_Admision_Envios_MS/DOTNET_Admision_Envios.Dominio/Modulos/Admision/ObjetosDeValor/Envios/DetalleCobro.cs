namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

// Los importes corresponden al cálculo de Tarifas en el momento de la venta.
public sealed record DetalleCobro(int IdTarifa, decimal PrecioBase, decimal KilosBase, decimal PrecioKiloExtra,
    decimal Flete, decimal TasaRecargo, decimal Recargo, decimal Subtotal, decimal PorcentajeIva, decimal Iva, decimal Total);

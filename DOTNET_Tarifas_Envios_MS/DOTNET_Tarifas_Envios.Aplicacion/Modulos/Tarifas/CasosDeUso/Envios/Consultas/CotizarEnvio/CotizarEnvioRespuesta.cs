namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

public sealed record CotizarEnvioRespuesta(
    int IdTarifa,
    decimal PrecioBase,
    decimal KilosBase,
    decimal PrecioKiloExtra,
    decimal Volumen,
    decimal Flete,
    decimal TasaRecargo,
    decimal Recargo,
    decimal Subtotal,
    decimal PorcentajeIva,
    decimal Iva,
    decimal Total);

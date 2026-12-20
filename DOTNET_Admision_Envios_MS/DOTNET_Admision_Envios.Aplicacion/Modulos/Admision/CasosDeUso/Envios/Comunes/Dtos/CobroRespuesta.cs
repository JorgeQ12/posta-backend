namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

public sealed record CobroRespuesta(decimal Volumen, decimal Flete, decimal TasaRecargo, decimal Recargo,
    decimal Subtotal, decimal PorcentajeIva, decimal Iva, decimal Total);

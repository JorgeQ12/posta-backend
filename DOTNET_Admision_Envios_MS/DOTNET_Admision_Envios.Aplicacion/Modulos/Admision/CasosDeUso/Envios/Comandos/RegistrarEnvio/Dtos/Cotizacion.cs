using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;

public sealed record Cotizacion(int IdTarifa, decimal PrecioBase, decimal KilosBase, decimal PrecioKiloExtra,
    decimal Volumen, decimal Flete, decimal TasaRecargo, decimal Recargo, decimal Subtotal,
    decimal PorcentajeIva, decimal Iva, decimal Total)
{
    public DetalleCobro CrearDetalle() =>
        new(IdTarifa, PrecioBase, KilosBase, PrecioKiloExtra, Flete, TasaRecargo, Recargo, Subtotal, PorcentajeIva, Iva, Total);

    public CobroRespuesta Desglose() => new(Volumen, Flete, TasaRecargo, Recargo, Subtotal, PorcentajeIva, Iva, Total);
}

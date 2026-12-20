using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio.Errores;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.ObjetosDeValor.Envios;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Validaciones;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

public sealed class CotizarEnvioManejador(IRepositorioLectura<Tarifa> tarifas)
    : IRequestHandler<CotizarEnvioConsulta, Resultado<CotizarEnvioRespuesta>>
{
    public async Task<Resultado<CotizarEnvioRespuesta>> Handle(CotizarEnvioConsulta consulta, CancellationToken cancelacion)
    {
        var datos = await tarifas.FirstOrDefaultAsync(new TarifaVigenteEspecificacion(), cancelacion)
            ?? throw new InvalidOperationException("No hay una tarifa configurada.");

        var paquete = new DatosPaquete(consulta.Peso, consulta.Largo, consulta.Ancho, consulta.Alto, consulta.ValorDeclarado);
        var tarifa = datos.ComoTarifa();
        try
        {
            var cobro = tarifa.Cotizar(paquete);
            return Resultado<CotizarEnvioRespuesta>.Correcto(new CotizarEnvioRespuesta(
                cobro.IdTarifa, cobro.PrecioBase, cobro.KilosBase, cobro.PrecioKiloExtra, cobro.Volumen,
                cobro.Flete, cobro.TasaRecargo, cobro.Recargo, cobro.Subtotal, cobro.PorcentajeIva,
                cobro.Iva, cobro.Total));
        }
        catch (PaqueteNoAdmitidoException error)
        {
            return Resultado<CotizarEnvioRespuesta>.Fallo(CotizarEnvioErrores.LimiteSuperado(error));
        }
        catch (OverflowException)
        {
            return Resultado<CotizarEnvioRespuesta>.Fallo(CotizarEnvioErrores.FueraDeRango);
        }
    }
}

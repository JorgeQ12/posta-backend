using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;

public sealed class ConsultarTarifaVigenteManejador(IRepositorioLectura<Tarifa> tarifas)
    : IRequestHandler<ConsultarTarifaVigenteConsulta, Resultado<ConsultarTarifaVigenteRespuesta>>
{
    public async Task<Resultado<ConsultarTarifaVigenteRespuesta>> Handle(
        ConsultarTarifaVigenteConsulta consulta, CancellationToken cancelacion)
    {
        var datos = await tarifas.FirstOrDefaultAsync(new TarifaVigenteEspecificacion(), cancelacion)
            ?? throw new InvalidOperationException("No hay una tarifa configurada.");

        var tarifa = datos.ComoTarifa();
        return Resultado<ConsultarTarifaVigenteRespuesta>.Correcto(new ConsultarTarifaVigenteRespuesta(
            tarifa.IdTarifa, tarifa.PrecioBase, tarifa.KilosBase, tarifa.PrecioKiloExtra, tarifa.VolumenMaximo,
            tarifa.ValorMaximo, tarifa.PorcentajeIva, datos.Recargos));
    }
}

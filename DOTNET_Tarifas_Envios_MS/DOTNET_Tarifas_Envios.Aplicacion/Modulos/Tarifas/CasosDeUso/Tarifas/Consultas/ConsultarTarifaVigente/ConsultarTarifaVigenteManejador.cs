using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;

public sealed class ConsultarTarifaVigenteManejador(IRepositorioLectura<Tarifa> tarifas)
    : IRequestHandler<ConsultarTarifaVigenteConsulta, Resultado<TarifaVigenteDto>>
{
    public async Task<Resultado<TarifaVigenteDto>> Handle(
        ConsultarTarifaVigenteConsulta consulta, CancellationToken cancelacion)
    {
        var datos = await tarifas.FirstOrDefaultAsync(new TarifaVigenteEspecificacion(), cancelacion)
            ?? throw new InvalidOperationException("No hay una tarifa configurada.");

        // El dominio comprueba que los rangos cubran el valor máximo sin vacíos ni cruces.
        _ = datos.ComoTarifa();
        return Resultado<TarifaVigenteDto>.Correcto(datos);
    }
}

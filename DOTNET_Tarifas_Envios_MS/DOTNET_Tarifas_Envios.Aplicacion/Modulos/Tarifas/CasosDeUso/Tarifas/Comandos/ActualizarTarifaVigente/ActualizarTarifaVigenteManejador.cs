using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;

public sealed class ActualizarTarifaVigenteManejador(
    IRepositorioEscritura<Tarifa> tarifas,
    IUnidadDeTrabajo unidad)
    : IRequestHandler<ActualizarTarifaVigenteComando, Resultado<TarifaVigenteDto>>
{
    public async Task<Resultado<TarifaVigenteDto>> Handle(
        ActualizarTarifaVigenteComando comando, CancellationToken cancelacion)
    {
        var recargos = comando.Recargos.OrderBy(r => r.Desde).ToList();
        var nueva = Tarifa.CrearVersion(comando.PrecioBase, comando.KilosBase, comando.PrecioKiloExtra,
            comando.VolumenMaximo, comando.ValorMaximo, comando.PorcentajeIva,
            recargos.Select(r => (r.Desde, r.Hasta, r.Tasa)));

        var guardada = await unidad.GuardarSiAsync(async ct =>
        {
            var vigente = await tarifas.FirstOrDefaultAsync(new TarifaVigenteEspecificacion(), ct);
            if (vigente?.IdTarifa != comando.IdTarifa) return false;
            tarifas.Agregar(nueva);
            return true;
        }, cancelacion);

        if (!guardada)
            return Resultado<TarifaVigenteDto>.Fallo(new Error(TipoError.Conflicto, "La tarifa cambió",
                "Consulta la tarifa vigente y revisa los cambios antes de guardar de nuevo."));

        return Resultado<TarifaVigenteDto>.Correcto(new TarifaVigenteDto(
            nueva.IdTarifa, nueva.PrecioBase, nueva.KilosBase, nueva.PrecioKiloExtra,
            nueva.VolumenMaximo, nueva.ValorMaximo, nueva.PorcentajeIva, recargos));
    }
}

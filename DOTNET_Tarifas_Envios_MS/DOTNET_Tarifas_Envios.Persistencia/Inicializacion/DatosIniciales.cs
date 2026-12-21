using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Persistencia.Inicializacion;

public sealed class DatosIniciales(
    IRepositorioEscritura<Tarifa> tarifas,
    IRepositorioEscritura<Recargo> recargos,
    IUnidadDeTrabajo unidad)
{
    private const int IdTarifaInicial = 1;

    /// <summary>Completa la tarifa inicial y sus rangos sin sobrescribir precios ni versiones posteriores.</summary>
    public async Task CargarAsync(CancellationToken cancelacion = default)
    {
        if (!await tarifas.AnyAsync(new TarifaPorIdEspecificacion(IdTarifaInicial), cancelacion))
        {
            tarifas.Agregar(new Tarifa(IdTarifaInicial, precioBase: 45_000, kilosBase: 5, precioKiloExtra: 2_000,
                volumenMaximo: 1.2m, valorMaximo: 1_500_000, porcentajeIva: 0.19m));
        }

        Recargo[] iniciales =
        [
            new(IdTarifaInicial, 0, 100_000, 0.01m, idRecargo: 1),
            new(IdTarifaInicial, 100_000, 500_000, 0.015m, idRecargo: 2),
            new(IdTarifaInicial, 500_000, 750_000, 0.025m, idRecargo: 3),
            new(IdTarifaInicial, 750_000, 1_000_000, 0.03m, idRecargo: 4),
            new(IdTarifaInicial, 1_000_000, 1_500_000, 0.04m, idRecargo: 5)
        ];

        var ids = iniciales.Select(r => r.IdRecargo).ToArray();
        var existentes = await recargos.ListAsync(new RecargosInicialesEspecificacion(IdTarifaInicial, ids), cancelacion);
        foreach (var inicial in iniciales)
        {
            // Un rango puede haber cambiado de límite o haberse recreado con otro identificador.
            if (!existentes.Any(r => r.IdRecargo == inicial.IdRecargo ||
                (r.IdTarifa == IdTarifaInicial && r.Desde == inicial.Desde)))
            {
                recargos.Agregar(inicial);
            }
        }

        await unidad.GuardarCambiosAsync(cancelacion);
    }
}

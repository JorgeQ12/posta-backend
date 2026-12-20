using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Persistencia.Inicializacion;

public sealed class DatosIniciales(
    IRepositorioEscritura<Tarifa> tarifas,
    IRepositorioEscritura<Recargo> recargos,
    IUnidadDeTrabajo unidad)
{
    private const int IdTarifaInicial = 1;

    public async Task CargarAsync(CancellationToken cancelacion = default)
    {
        if (!await tarifas.AnyAsync(new TarifaPorIdEspecificacion(IdTarifaInicial), cancelacion))
        {
            tarifas.Agregar(new Tarifa(IdTarifaInicial, precioBase: 45000, kilosBase: 5, precioKiloExtra: 2000,
                volumenMaximo: 1.2m, valorMaximo: 1500000, porcentajeIva: 0.19m));
        }

        Recargo[] iniciales =
        [
            CrearRecargo(1, 0, 100000, 0.01m),
            CrearRecargo(2, 100000, 500000, 0.015m),
            CrearRecargo(3, 500000, 750000, 0.025m),
            CrearRecargo(4, 750000, 1000000, 0.03m),
            CrearRecargo(5, 1000000, 1500000, 0.04m)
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

    private static Recargo CrearRecargo(int id, decimal desde, decimal hasta, decimal tasa) =>
        new(IdTarifaInicial, desde, hasta, tasa, id);
}

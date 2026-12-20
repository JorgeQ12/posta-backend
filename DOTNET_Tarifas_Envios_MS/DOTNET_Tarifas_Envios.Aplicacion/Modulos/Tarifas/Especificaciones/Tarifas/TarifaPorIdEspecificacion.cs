using Ardalis.Specification;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;

public sealed class TarifaPorIdEspecificacion : Specification<Tarifa>
{
    public TarifaPorIdEspecificacion(int idTarifa)
    {
        Query.Where(t => t.IdTarifa == idTarifa);
    }
}

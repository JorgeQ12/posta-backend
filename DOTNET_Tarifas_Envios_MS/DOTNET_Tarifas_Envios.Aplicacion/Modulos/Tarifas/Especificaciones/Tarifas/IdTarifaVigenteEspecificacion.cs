using Ardalis.Specification;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;

/// <summary>Obtiene solo la versión que se compara antes de guardar una tarifa nueva.</summary>
public sealed class IdTarifaVigenteEspecificacion : Specification<Tarifa, int>
{
    public IdTarifaVigenteEspecificacion()
    {
        Query.OrderByDescending(t => t.IdTarifa);
        Query.Select(t => t.IdTarifa);
    }
}

using Ardalis.Specification;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;

public sealed class CiudadPorCodigo : SingleResultSpecification<Ciudad>
{
    public CiudadPorCodigo(string codigo) => Query.Where(c => c.IdCiudad == codigo);
}

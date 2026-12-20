using Ardalis.Specification;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;

public sealed class CodigosDeCiudad : Specification<Ciudad, string>
{
    public CodigosDeCiudad() => Query.Select(ciudad => ciudad.IdCiudad);
}

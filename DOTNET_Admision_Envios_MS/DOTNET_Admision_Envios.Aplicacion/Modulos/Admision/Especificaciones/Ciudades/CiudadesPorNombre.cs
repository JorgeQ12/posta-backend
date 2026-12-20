using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;

public sealed class CiudadesPorNombre : Specification<Ciudad, ConsultarCiudadesRespuesta>
{
    public CiudadesPorNombre()
    {
        Query.OrderBy(c => c.Nombre);
        Query.Select(c => new ConsultarCiudadesRespuesta(c.IdCiudad, c.Nombre));
    }
}

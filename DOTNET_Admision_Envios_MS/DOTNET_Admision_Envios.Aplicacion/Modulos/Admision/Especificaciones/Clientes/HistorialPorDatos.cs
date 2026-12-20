using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Clientes;

public sealed class HistorialPorDatos : Specification<HistorialCliente>
{
    public HistorialPorDatos(Cliente cliente, Persona persona, Ciudad ciudad)
    {
        Query.Where(h => h.Cliente == cliente &&
            h.PrimerNombre == persona.PrimerNombre && h.SegundoNombre == persona.SegundoNombre &&
            h.PrimerApellido == persona.PrimerApellido && h.SegundoApellido == persona.SegundoApellido &&
            h.Telefono == persona.Telefono && h.IdCiudad == ciudad.IdCiudad &&
            h.NombreCiudad == ciudad.Nombre && h.Direccion == persona.Direccion);
    }
}

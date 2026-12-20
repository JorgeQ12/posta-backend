using Ardalis.Specification;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Clientes;

public sealed class ClientePorDocumento : SingleResultSpecification<Cliente>
{
    public ClientePorDocumento(string tipo, string documento)
    {
        var numero = documento.ToUpperInvariant();
        Query.Where(c => c.TipoDocumento == tipo && c.Documento == numero);
    }
}

using Ardalis.Specification;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;

public sealed class ConsecutivoDeGuia : SingleResultSpecification<Consecutivo>
{
    public ConsecutivoDeGuia() => Query.Where(c => c.TipoDocumento == Consecutivo.TipoGuia);
}

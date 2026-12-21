using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Reportes;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;

public sealed class ConsultarVentasManejador(IRepositorioLectura<Envio> repositorio)
    : IRequestHandler<ConsultarVentasConsulta, Resultado<ConsultarVentasRespuesta>>
{
    public async Task<Resultado<ConsultarVentasRespuesta>> Handle(ConsultarVentasConsulta consulta, CancellationToken ct)
    {
        var (pagina, tamano, prefijoGuia) = consulta;
        var inicio = (pagina - 1L) * tamano;
        var criterio = new VentasPorPagina((int)Math.Min(inicio, int.MaxValue), tamano, prefijoGuia);
        // Ardalis omite la paginación al contar y conserva los filtros de la consulta.
        var total = await repositorio.CountAsync(criterio, ct);
        var ventas = inicio >= total ? [] : await repositorio.ListAsync(criterio, ct);
        return Resultado<ConsultarVentasRespuesta>.Correcto(new(pagina, tamano, total, ventas));
    }
}

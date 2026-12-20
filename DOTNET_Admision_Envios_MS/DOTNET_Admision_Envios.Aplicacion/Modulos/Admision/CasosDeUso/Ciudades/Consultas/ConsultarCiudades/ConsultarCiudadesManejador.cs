using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;

public sealed class ConsultarCiudadesManejador(IRepositorioLectura<Ciudad> repositorio)
    : IRequestHandler<ConsultarCiudadesConsulta, Resultado<List<ConsultarCiudadesRespuesta>>>
{
    public async Task<Resultado<List<ConsultarCiudadesRespuesta>>> Handle(ConsultarCiudadesConsulta consulta, CancellationToken ct)
    {
        var ciudades = await repositorio.ListAsync(new CiudadesPorNombre(), ct);
        return Resultado<List<ConsultarCiudadesRespuesta>>.Correcto(ciudades);
    }
}

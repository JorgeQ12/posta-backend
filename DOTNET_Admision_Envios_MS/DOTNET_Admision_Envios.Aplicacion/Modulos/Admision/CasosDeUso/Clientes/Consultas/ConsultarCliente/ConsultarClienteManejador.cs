using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente.Errores;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Clientes;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;

public sealed class ConsultarClienteManejador(IRepositorioLectura<Envio> envios)
    : IRequestHandler<ConsultarClienteConsulta, Resultado<ConsultarClienteRespuesta>>
{
    public async Task<Resultado<ConsultarClienteRespuesta>> Handle(ConsultarClienteConsulta consulta, CancellationToken ct)
    {
        var criterio = new UltimosDatosDelCliente(consulta.TipoDocumento, consulta.Documento);
        var cliente = await envios.FirstOrDefaultAsync(criterio, ct);
        return cliente is null
            ? Resultado<ConsultarClienteRespuesta>.Fallo(ErroresConsultaCliente.ClienteNoEncontrado)
            : Resultado<ConsultarClienteRespuesta>.Correcto(cliente);
    }
}

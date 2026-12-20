using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio.Errores;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;

public sealed class ConsultarEnvioManejador(IRepositorioLectura<Envio> repositorio)
    : IRequestHandler<ConsultarEnvioConsulta, Resultado<ConsultarEnvioRespuesta>>
{
    public async Task<Resultado<ConsultarEnvioRespuesta>> Handle(ConsultarEnvioConsulta consulta, CancellationToken ct)
    {
        var criterio = new EnvioPorNumero(new NumeroGuia(consulta.NumeroGuia));
        var envio = await repositorio.SingleOrDefaultAsync(criterio, ct);
        return envio is null
            ? Resultado<ConsultarEnvioRespuesta>.Fallo(ErroresConsultaEnvio.GuiaNoEncontrada)
            : Resultado<ConsultarEnvioRespuesta>.Correcto(envio);
    }
}

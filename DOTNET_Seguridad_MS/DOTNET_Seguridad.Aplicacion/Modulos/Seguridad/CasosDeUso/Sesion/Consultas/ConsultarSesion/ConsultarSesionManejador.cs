using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion.Errores;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using MediatR;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;

public sealed class ConsultarSesionManejador(ISesionActual sesion)
    : IRequestHandler<ConsultarSesionConsulta, Resultado<ConsultarSesionRespuesta>>
{
    public Task<Resultado<ConsultarSesionRespuesta>> Handle(ConsultarSesionConsulta consulta, CancellationToken cancelacion) =>
        Task.FromResult(sesion.Consultar() is { } actual
            ? Resultado<ConsultarSesionRespuesta>.Correcto(actual)
            : Resultado<ConsultarSesionRespuesta>.Fallo(ErroresConsultaSesion.SesionInvalida));
}

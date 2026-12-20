using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion.Errores;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using MediatR;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;

public sealed class ConsultarSesionManejador(ISesionActual sesion)
    : IRequestHandler<ConsultarSesionConsulta, Resultado<ConsultarSesionRespuesta>>
{
    public Task<Resultado<ConsultarSesionRespuesta>> Handle(ConsultarSesionConsulta consulta, CancellationToken cancelacion)
    {
        var actual = sesion.Consultar();
        var resultado = actual is null
            ? Resultado<ConsultarSesionRespuesta>.Fallo(ErroresConsultaSesion.SesionInvalida)
            : Resultado<ConsultarSesionRespuesta>.Correcto(
                new(actual.Usuario, actual.ExpiraEnUtc, actual.Rol, actual.Permisos));

        return Task.FromResult(resultado);
    }
}

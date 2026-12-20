using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using MediatR;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.CerrarSesion;

public sealed class CerrarSesionManejador(ISesionActual sesion)
    : IRequestHandler<CerrarSesionComando, Resultado<CerrarSesionRespuesta>>
{
    public Task<Resultado<CerrarSesionRespuesta>> Handle(CerrarSesionComando comando, CancellationToken cancelacion)
    {
        sesion.Cerrar();
        return Task.FromResult(Resultado<CerrarSesionRespuesta>.Correcto(new()));
    }
}

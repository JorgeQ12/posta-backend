using MediatR;
using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;

public sealed class IniciarSesionComando : IRequest<Resultado<IniciarSesionRespuesta>>
{
    public string? Usuario { get; init; }
    public string? Clave { get; init; }
}

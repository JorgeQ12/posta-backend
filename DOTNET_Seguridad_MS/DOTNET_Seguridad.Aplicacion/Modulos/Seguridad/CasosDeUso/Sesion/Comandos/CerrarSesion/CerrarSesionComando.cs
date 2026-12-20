using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.CerrarSesion;

public sealed record CerrarSesionComando : IRequest<Resultado<CerrarSesionRespuesta>>;

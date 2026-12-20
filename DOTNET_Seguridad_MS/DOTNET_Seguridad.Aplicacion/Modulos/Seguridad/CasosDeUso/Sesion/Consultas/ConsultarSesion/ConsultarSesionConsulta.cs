using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;

public sealed record ConsultarSesionConsulta : IRequest<Resultado<ConsultarSesionRespuesta>>;

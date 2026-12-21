using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;

public sealed record ConsultarEnvioConsulta(string NumeroGuia) : IRequest<Resultado<ConsultarEnvioRespuesta>>;

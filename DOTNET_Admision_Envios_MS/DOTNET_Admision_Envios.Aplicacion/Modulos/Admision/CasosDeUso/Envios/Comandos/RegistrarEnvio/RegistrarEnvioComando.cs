using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;

public sealed record RegistrarEnvioComando(Persona Remitente, Persona Destinatario, DatosPaquete Paquete,
    decimal TotalAceptado, Guid IdUsuario) : IRequest<Resultado<RegistrarEnvioRespuesta>>;

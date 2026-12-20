using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;

public sealed record ConsultarEnvioRespuesta(long NumeroGuia, DateTimeOffset FechaCreacion, PersonaRegistrada Remitente,
    PersonaRegistrada Destinatario, DatosPaquete Paquete, CobroRespuesta Cobro);

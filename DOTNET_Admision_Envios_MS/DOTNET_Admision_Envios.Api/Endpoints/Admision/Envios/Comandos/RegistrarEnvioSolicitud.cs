using System.Text.Json.Serialization;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

namespace DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Comandos;

// El identificador del operador solo puede proceder de la sesión validada.
public sealed record RegistrarEnvioSolicitud(
    Persona Remitente, Persona Destinatario, DatosPaquete Paquete, [property: JsonRequired] decimal TotalAceptado);

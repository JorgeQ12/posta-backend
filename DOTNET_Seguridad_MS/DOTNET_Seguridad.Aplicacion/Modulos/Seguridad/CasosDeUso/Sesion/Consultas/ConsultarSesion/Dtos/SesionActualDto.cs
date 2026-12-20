namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion.Dtos;

public sealed record SesionActualDto(string Usuario, DateTime ExpiraEnUtc, string Rol, string[] Permisos);

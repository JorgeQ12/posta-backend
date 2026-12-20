namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;

public sealed record ConsultarSesionRespuesta(string Usuario, DateTime ExpiraEnUtc, string Rol, string[] Permisos);

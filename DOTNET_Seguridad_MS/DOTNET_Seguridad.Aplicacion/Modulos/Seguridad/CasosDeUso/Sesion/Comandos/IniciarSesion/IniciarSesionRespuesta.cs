namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;

public sealed record IniciarSesionRespuesta(string Usuario, DateTime ExpiraEnUtc, string Rol, string[] Permisos);

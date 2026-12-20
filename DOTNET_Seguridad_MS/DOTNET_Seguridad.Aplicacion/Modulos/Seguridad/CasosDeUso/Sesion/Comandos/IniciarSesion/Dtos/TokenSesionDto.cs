namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;

public sealed class TokenSesionDto(string valor, DateTime expiraEnUtc, string rol, string[] permisos)
{
    public string Valor { get; } = valor;
    public DateTime ExpiraEnUtc { get; } = expiraEnUtc;
    public string Rol { get; } = rol;
    public string[] Permisos { get; } = permisos;
}

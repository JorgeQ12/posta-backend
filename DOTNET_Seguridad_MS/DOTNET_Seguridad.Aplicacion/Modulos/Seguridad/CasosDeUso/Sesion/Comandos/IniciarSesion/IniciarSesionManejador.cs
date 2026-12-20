using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Errores;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Especificaciones.Sesion;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using MediatR;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;

public sealed class IniciarSesionManejador(
    IRepositorioLectura<Usuario> usuarios,
    IServicioClaves claves,
    IEmisorToken emisor,
    ISesionActual sesion) : IRequestHandler<IniciarSesionComando, Resultado<IniciarSesionRespuesta>>
{
    public async Task<Resultado<IniciarSesionRespuesta>> Handle(IniciarSesionComando solicitud, CancellationToken cancelacion)
    {
        var consulta = new CredencialPorNombreEspecificacion(solicitud.Usuario!.Trim());
        var usuario = await usuarios.SingleOrDefaultAsync(consulta, cancelacion);

        if (!claves.EsValida(usuario, solicitud.Clave!) || usuario is null)
            return Resultado<IniciarSesionRespuesta>.Fallo(ErroresInicioSesion.CredencialesInvalidas);

        var token = emisor.Emitir(usuario.IdUsuario, usuario.NombreUsuario, usuario.Rol);
        sesion.Iniciar(token);

        return Resultado<IniciarSesionRespuesta>.Correcto(
            new(usuario.NombreUsuario, token.ExpiraEnUtc, token.Rol, token.Permisos));
    }
}

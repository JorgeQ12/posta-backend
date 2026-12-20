using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion.Dtos;

namespace DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;

public interface ISesionActual
{
    void Iniciar(TokenSesionDto token);
    SesionActualDto? Consultar();
    void Cerrar();
}

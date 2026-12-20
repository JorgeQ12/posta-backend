using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Especificaciones.Sesion;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using DOTNET_Seguridad.Persistencia.Opciones;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Seguridad.Persistencia.Inicializacion;

public sealed class DatosIniciales(
    IRepositorioEscritura<Usuario> usuarios,
    IUnidadDeTrabajo unidadDeTrabajo,
    [FromKeyedServices(RolUsuario.Operador)] OpcionesCuenta operador,
    [FromKeyedServices(RolUsuario.Consulta)] OpcionesCuenta consulta,
    IServicioClaves claves)
{
    public async Task CrearUsuariosAsync(CancellationToken cancelacion = default)
    {
        var conConsulta = !string.IsNullOrWhiteSpace(consulta.Usuario) || !string.IsNullOrWhiteSpace(consulta.Clave);
        if (conConsulta && string.Equals(operador.Usuario.Trim(), consulta.Usuario.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Operador:Usuario y Consulta:Usuario deben ser diferentes.");

        await AgregarSiFaltaAsync(operador, RolUsuario.Operador, cancelacion);
        if (conConsulta)
            await AgregarSiFaltaAsync(consulta, RolUsuario.Consulta, cancelacion);

        await unidadDeTrabajo.GuardarCambiosAsync(cancelacion);
    }

    private async Task AgregarSiFaltaAsync(OpcionesCuenta cuenta, RolUsuario rol, CancellationToken cancelacion)
    {
        var nombre = cuenta.Usuario.Trim();
        if (string.IsNullOrEmpty(nombre))
            throw new InvalidOperationException($"Configura {rol}:Usuario para la carga inicial.");

        // La comprobación usa la conexión de escritura para evitar retrasos de réplica.
        if (await usuarios.AnyAsync(new UsuarioPorNombreEspecificacion(nombre), cancelacion))
            return;

        var clave = cuenta.Clave;
        if (string.IsNullOrWhiteSpace(clave))
            throw new InvalidOperationException($"Configura {rol}:Clave para crear la cuenta.");

        usuarios.Agregar(new Usuario(nombre, claves.GenerarHash(nombre, clave), rol));
    }
}

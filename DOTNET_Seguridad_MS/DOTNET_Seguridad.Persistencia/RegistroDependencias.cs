using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Persistencia.Contextos;
using DOTNET_Seguridad.Persistencia.Inicializacion;
using DOTNET_Seguridad.Persistencia.Opciones;
using DOTNET_Seguridad.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Seguridad.Persistencia;

public static class RegistroDependencias
{
    public static IServiceCollection AgregarPersistencia(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var lectura = LeerConexion(configuracion, "Lectura");
        var escritura = LeerConexion(configuracion, "Escritura");

        servicios.AddDbContext<ContextoLectura>(opciones => opciones.UseNpgsql(lectura));
        servicios.AddDbContext<ContextoEscritura>(opciones => opciones.UseNpgsql(escritura,
            postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "seguridad")));

        servicios.AddScoped(typeof(IRepositorioLectura<>), typeof(RepositorioLectura<>));
        servicios.AddScoped(typeof(IRepositorioEscritura<>), typeof(RepositorioEscritura<>));
        servicios.AddScoped<IUnidadDeTrabajo>(proveedor => proveedor.GetRequiredService<ContextoEscritura>());
        servicios.AddKeyedSingleton(RolUsuario.Operador, configuracion.GetSection("Operador").Get<OpcionesCuenta>() ?? new());
        servicios.AddKeyedSingleton(RolUsuario.Consulta, configuracion.GetSection("Consulta").Get<OpcionesCuenta>() ?? new());
        servicios.AddScoped<DatosIniciales>();
        return servicios;
    }

    private static string LeerConexion(IConfiguration configuracion, string nombre)
    {
        var conexion = configuracion.GetConnectionString(nombre);
        if (string.IsNullOrWhiteSpace(conexion))
            throw new InvalidOperationException($"Configura ConnectionStrings:{nombre}.");

        return conexion;
    }
}

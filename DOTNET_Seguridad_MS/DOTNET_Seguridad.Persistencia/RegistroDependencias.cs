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
        var conexiones = OpcionesConexion.Leer(configuracion);

        servicios.AddDbContext<ContextoLectura>(opciones => opciones.UseNpgsql(conexiones.Lectura));
        servicios.AddDbContext<ContextoEscritura>(opciones => opciones.UseNpgsql(conexiones.Escritura,
            postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "seguridad")));

        servicios.AddScoped(typeof(IRepositorioLectura<>), typeof(RepositorioLectura<>));
        servicios.AddScoped(typeof(IRepositorioEscritura<>), typeof(RepositorioEscritura<>));
        servicios.AddScoped<IUnidadDeTrabajo>(proveedor => proveedor.GetRequiredService<ContextoEscritura>());
        servicios.AddKeyedSingleton(RolUsuario.Operador, configuracion.GetSection("Operador").Get<OpcionesCuenta>() ?? new());
        servicios.AddKeyedSingleton(RolUsuario.Consulta, configuracion.GetSection("Consulta").Get<OpcionesCuenta>() ?? new());
        servicios.AddScoped<DatosIniciales>();
        return servicios;
    }
}

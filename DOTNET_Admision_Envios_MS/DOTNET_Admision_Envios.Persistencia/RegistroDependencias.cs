using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using DOTNET_Admision_Envios.Persistencia.Inicializacion;
using DOTNET_Admision_Envios.Persistencia.Repositorios;
using DOTNET_Admision_Envios.Persistencia.Transacciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Persistencia;

public static class RegistroDependencias
{
    public static void AgregarPersistencia(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var lectura = LeerConexion(configuracion, "Lectura");
        var escritura = LeerConexion(configuracion, "Escritura");

        servicios.AddDbContext<ContextoLectura>(opciones => opciones.UseNpgsql(lectura));
        servicios.AddDbContext<ContextoEscritura>(opciones => opciones.UseNpgsql(escritura,
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", ContextoEscritura.Esquema)));
        servicios.AddScoped(typeof(IRepositorioLectura<>), typeof(RepositorioLectura<>));
        servicios.AddScoped(typeof(IRepositorioEscritura<>), typeof(RepositorioEscritura<>));
        servicios.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
        servicios.AddScoped<DatosIniciales>();
    }

    private static string LeerConexion(IConfiguration configuracion, string nombre)
    {
        var conexion = configuracion.GetConnectionString(nombre);
        if (string.IsNullOrWhiteSpace(conexion))
            throw new InvalidOperationException($"Falta configurar ConnectionStrings:{nombre}.");

        return conexion;
    }
}

using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Persistencia.Contextos;
using DOTNET_Tarifas_Envios.Persistencia.Inicializacion;
using DOTNET_Tarifas_Envios.Persistencia.Opciones;
using DOTNET_Tarifas_Envios.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Tarifas_Envios.Persistencia;

public static class RegistroDependencias
{
    public static void AgregarPersistencia(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var conexiones = OpcionesConexion.Leer(configuracion);

        servicios.AddDbContext<ContextoEscritura>(opciones => opciones.UseNpgsql(conexiones.Escritura,
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "tarifas")));
        servicios.AddDbContext<ContextoLectura>(opciones => opciones.UseNpgsql(conexiones.Lectura));
        servicios.AddScoped(typeof(IRepositorioLectura<>), typeof(RepositorioLectura<>));
        servicios.AddScoped(typeof(IRepositorioEscritura<>), typeof(RepositorioEscritura<>));
        servicios.AddScoped<IUnidadDeTrabajo>(proveedor => proveedor.GetRequiredService<ContextoEscritura>());
        servicios.AddScoped<DatosIniciales>();
    }
}

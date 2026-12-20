using System.Data.Common;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Persistencia;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Persistencia;

public class SeparacionRepositoriosPruebas
{
    [Theory]
    [InlineData("Lectura")]
    [InlineData("Escritura")]
    public void ExigeAmbasConexiones(string omitida)
    {
        var configuracion = ConfigurarConexiones();
        configuracion[$"ConnectionStrings:{omitida}"] = " ";
        var error = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AgregarPersistencia(configuracion));
        Assert.Contains($"ConnectionStrings:{omitida}", error.Message);
    }

    [Fact]
    public async Task SoloEscrituraAdmiteCambiosYMigraciones()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(ConfigurarConexiones());
        await using var proveedor = servicios.BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var lectura = alcance.ServiceProvider.GetRequiredService<ContextoLectura>();
        var escritura = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();

        Assert.Equal(QueryTrackingBehavior.NoTracking, lectura.ChangeTracker.QueryTrackingBehavior);
        Assert.Equal(QueryTrackingBehavior.TrackAll, escritura.ChangeTracker.QueryTrackingBehavior);
        Assert.Empty(lectura.Database.GetMigrations());
        Assert.Contains("20261220203340_InicialAdmision", escritura.Database.GetMigrations());
        Assert.Equal(escritura.Database.GenerateCreateScript(), lectura.Database.GenerateCreateScript());
        Assert.Throws<InvalidOperationException>(() => lectura.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => lectura.SaveChangesAsync());
    }

    [Fact]
    public async Task ElCatalogoUsaLecturaYElConsecutivoUsaLaMismaConexionQueLaUnidadDeTrabajo()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(ConfigurarConexiones());
        var interceptor = new InterceptarConexion();
        servicios.ConfigureDbContext<ContextoLectura>(o => o.AddInterceptors(interceptor));
        servicios.ConfigureDbContext<ContextoEscritura>(o => o.AddInterceptors(interceptor));
        await using var proveedor = servicios.BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var lectura = alcance.ServiceProvider.GetRequiredService<IRepositorioLectura<Ciudad>>();
        var escritura = alcance.ServiceProvider.GetRequiredService<IRepositorioEscritura<Consecutivo>>();
        var unidad = alcance.ServiceProvider.GetRequiredService<IUnidadDeTrabajo>();

        var consulta = await Assert.ThrowsAsync<ConexionInterceptada>(() => lectura.ListAsync(new CiudadesPorNombre()));
        var consecutivo = await Assert.ThrowsAsync<ConexionInterceptada>(() => escritura.SingleOrDefaultAsync(new ConsecutivoDeGuia()));
        var transaccion = await Assert.ThrowsAsync<ConexionInterceptada>(() => unidad.EjecutarAsync(_ => Task.FromResult(1), default));
        Assert.Equal("lector", consulta.Conexion.Database);
        Assert.Equal("escritor", consecutivo.Conexion.Database);
        Assert.Same(consecutivo.Conexion, transaccion.Conexion);
    }

    [Fact]
    public async Task AgregarEntidadesDistintasDejaLosCambiosPendientesEnElMismoContexto()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(ConfigurarConexiones());
        await using var proveedor = servicios.BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var ambito = alcance.ServiceProvider;
        ambito.GetRequiredService<IRepositorioEscritura<Ciudad>>().Agregar(new Ciudad("11001", "Bogotá"));
        ambito.GetRequiredService<IRepositorioEscritura<Consecutivo>>().Agregar(Consecutivo.ParaGuias());

        var cambios = ambito.GetRequiredService<ContextoEscritura>().ChangeTracker.Entries().ToList();
        Assert.Equal(2, cambios.Count);
        Assert.All(cambios, entrada => Assert.Equal(EntityState.Added, entrada.State));
        Assert.Empty(ambito.GetRequiredService<ContextoLectura>().ChangeTracker.Entries());
    }

    private static IConfigurationRoot ConfigurarConexiones() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Lectura"] = "Host=postgres.test;Database=lector",
            ["ConnectionStrings:Escritura"] = "Host=postgres.test;Database=escritor"
        }).Build();

    // Captura la conexión que EF intentaría abrir sin depender de un servidor PostgreSQL.
    private sealed class InterceptarConexion : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
            => throw new ConexionInterceptada(connection);
    }

    private sealed class ConexionInterceptada(DbConnection conexion) : Exception
    {
        public DbConnection Conexion { get; } = conexion;
    }
}

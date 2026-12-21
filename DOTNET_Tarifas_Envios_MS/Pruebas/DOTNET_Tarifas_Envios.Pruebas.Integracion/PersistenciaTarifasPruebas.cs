using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.ObjetosDeValor.Envios;
using DOTNET_Tarifas_Envios.Persistencia;
using DOTNET_Tarifas_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Integracion;

public sealed class PersistenciaTarifasPruebas
{
    [Fact]
    public async Task SoloUnConflictoDeSerializacionSeInterpretaComoEdicionConcurrente()
    {
        await using var servidor = new ServidorTarifas();
        await using var alcance = servidor.Services.CreateAsyncScope();
        var unidad = alcance.ServiceProvider.GetRequiredService<IUnidadDeTrabajo>();
        var conflicto = new PostgresException("Conflicto concurrente", "ERROR", "ERROR", PostgresErrorCodes.SerializationFailure);
        var sinConexion = new PostgresException("Sin conexión", "ERROR", "ERROR", PostgresErrorCodes.ConnectionFailure);

        var guardado = await unidad.GuardarSiAsync(_ => throw new DbUpdateException("Error al confirmar", conflicto));

        Assert.False(guardado);
        await Assert.ThrowsAsync<PostgresException>(() => unidad.GuardarSiAsync(_ => throw sinConexion));
    }

    [Theory]
    [InlineData("Lectura")]
    [InlineData("Escritura")]
    public void ExigeLasDosConexiones(string faltante)
    {
        var configuracion = Configuracion();
        configuracion[$"ConnectionStrings:{faltante}"] = " ";
        var servicios = new ServiceCollection();

        var error = Assert.Throws<InvalidOperationException>(() => servicios.AgregarPersistencia(configuracion));

        Assert.Contains($"ConnectionStrings:{faltante}", error.Message);
    }

    [Fact]
    public async Task LaMigracionOriginalCoincideConElModeloDeEscritura()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(Configuracion());
        await using var proveedor = servicios.BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var escritura = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();

        Assert.Contains("20261220203238_CrearTarifas", escritura.Database.GetMigrations());
        Assert.False(escritura.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task CadaContextoUsaSuConexionYLaUnidadDeTrabajoComparteElDeEscritura()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(Configuracion());
        await using var proveedor = servicios.BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var escritura = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
        var lectura = alcance.ServiceProvider.GetRequiredService<ContextoLectura>();

        Assert.Equal("Host=primaria", escritura.Database.GetConnectionString());
        Assert.Equal("Host=replica", lectura.Database.GetConnectionString());
        Assert.Same(escritura, alcance.ServiceProvider.GetRequiredService<IUnidadDeTrabajo>());
        Assert.Equal(QueryTrackingBehavior.NoTracking, lectura.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => lectura.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => lectura.SaveChangesAsync());
    }

    [Fact]
    public async Task LosDosRepositoriosAgreganSinGuardarHastaQueSeConfirmaLaUnidadDeTrabajo()
    {
        await using var servidor = new ServidorTarifas();
        await using var alcance = servidor.Services.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var tarifas = servicios.GetRequiredService<IRepositorioEscritura<Tarifa>>();
        var recargos = servicios.GetRequiredService<IRepositorioEscritura<Recargo>>();
        var lectura = servicios.GetRequiredService<ContextoLectura>();
        var unidad = servicios.GetRequiredService<IUnidadDeTrabajo>();

        tarifas.Agregar(new Tarifa(1, 45000, 5, 2000, 1.2m, 1500000, 0.19m));
        recargos.Agregar(new Recargo(1, 0, 1500000, 0.01m, 1));

        Assert.False(await lectura.Tarifas.AnyAsync());
        Assert.False(await lectura.Recargos.AnyAsync());
        Assert.Equal(2, await unidad.GuardarCambiosAsync());
        Assert.True(await lectura.Tarifas.AnyAsync());
        Assert.True(await lectura.Recargos.AnyAsync());
    }

    [Fact]
    public async Task LaCargaReponeElRangoFaltanteYConservaLosValoresEditados()
    {
        await using var servidor = new ServidorTarifas();
        await servidor.InitializeAsync();
        await using (var alcance = servidor.Services.CreateAsyncScope())
        {
            var datos = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();
            var tarifa = await datos.Tarifas.SingleAsync();
            var primero = await datos.Recargos.SingleAsync(r => r.IdRecargo == 1);
            datos.Entry(tarifa).Property(t => t.PrecioBase).CurrentValue = 50000;
            datos.Entry(primero).Property(r => r.Tasa).CurrentValue = 0.02m;
            datos.Recargos.Remove(await datos.Recargos.SingleAsync(r => r.IdRecargo == 3));
            await datos.GuardarCambiosAsync();
        }

        await servidor.InitializeAsync();
        await servidor.InitializeAsync();

        await using var consulta = servidor.Services.CreateAsyncScope();
        var lectura = consulta.ServiceProvider.GetRequiredService<ContextoLectura>();
        var vigente = await lectura.Tarifas.Include(t => t.Recargos).SingleAsync();
        Assert.Equal(50000m, vigente.PrecioBase);
        Assert.Equal(5, vigente.Recargos.Count);
        Assert.Equal(0.02m, vigente.Cotizar(new DatosPaquete(4, 1, 1, 1, 80000)).TasaRecargo);
        Assert.Equal(0.025m, vigente.Cotizar(new DatosPaquete(4, 1, 1, 1, 600000)).TasaRecargo);
    }

    private static ConfigurationManager Configuracion() => new()
    {
        ["ConnectionStrings:Escritura"] = "Host=primaria",
        ["ConnectionStrings:Lectura"] = "Host=replica"
    };
}

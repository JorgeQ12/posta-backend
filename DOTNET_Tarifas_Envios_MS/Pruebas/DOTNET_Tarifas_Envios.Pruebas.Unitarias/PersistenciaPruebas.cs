using Ardalis.Specification;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using DOTNET_Tarifas_Envios.Persistencia;
using DOTNET_Tarifas_Envios.Persistencia.Contextos;
using DOTNET_Tarifas_Envios.Persistencia.Inicializacion;
using DOTNET_Tarifas_Envios.Persistencia.Migraciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Unitarias;

public sealed class PersistenciaPruebas
{
    [Theory]
    [InlineData("Lectura")]
    [InlineData("Escritura")]
    public void ExigeAmbasConexionesAntesDeRegistrarLosContextos(string ausente)
    {
        var configuracion = Conexiones();
        configuracion[$"ConnectionStrings:{ausente}"] = " ";

        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarPersistencia(configuracion));

        Assert.Contains($"ConnectionStrings:{ausente}", error.Message);
    }

    [Fact]
    public async Task LaLecturaEsInmutableYLaEscrituraComparteElSeguimientoDeLaUnidadDeTrabajo()
    {
        using var servicios = CrearProveedor();
        using var alcance = servicios.CreateScope();
        var proveedor = alcance.ServiceProvider;
        var lectura = proveedor.GetRequiredService<ContextoLectura>();
        var escritura = proveedor.GetRequiredService<ContextoEscritura>();

        Assert.Equal("lectura", lectura.Database.GetDbConnection().Database);
        Assert.Equal(QueryTrackingBehavior.NoTracking, lectura.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => lectura.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => lectura.SaveChangesAsync());

        var tarifa = Tarifa.CrearVersion(15000, 1, 0, 1, 10000, 0, [(0, 10000, 0)]);
        proveedor.GetRequiredService<IRepositorioEscritura<Tarifa>>().Agregar(tarifa);

        Assert.Equal("escritura", escritura.Database.GetDbConnection().Database);
        Assert.Same(escritura, proveedor.GetRequiredService<IUnidadDeTrabajo>());
        Assert.Same(tarifa, Assert.Single(escritura.Tarifas.Local));
        var recargo = Assert.Single(escritura.Recargos.Local);
        Assert.Same(Assert.Single(tarifa.Recargos), recargo);
        // Las marcas de auditoría las asigna PostgreSQL al persistir los cambios.
        Assert.Equal(default, tarifa.FechaCreacion);
        Assert.Equal(default, recargo.FechaCreacion);
        Assert.Null(tarifa.FechaActualizacion);
        Assert.Null(recargo.FechaActualizacion);
        Assert.Empty(lectura.Tarifas.Local);
    }

    [Fact]
    public void ElModeloActualCoincideConLaInstantaneaYMantieneLosLimitesUnicosPorTarifa()
    {
        using var servicios = CrearProveedor();
        using var alcance = servicios.CreateScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();

        Assert.False(contexto.Database.HasPendingModelChanges());
        var recargo = contexto.Recargos.EntityType;
        Assert.Equal("tarifas", recargo.GetSchema());
        Assert.Equal(DeleteBehavior.Restrict, Assert.Single(recargo.GetForeignKeys()).DeleteBehavior);
        var indice = Assert.Single(recargo.GetIndexes(), i => i.IsUnique);
        Assert.Equal(["IdTarifa", "Desde"], indice.Properties.Select(p => p.Name));
    }

    [Fact]
    public void LaMigracionPreservaLaRelacionYRevierteLasTablasEnOrdenDeDependencia()
    {
        var migracion = new CrearTarifas();
        var tablas = migracion.UpOperations.OfType<CreateTableOperation>().ToArray();
        Assert.Equal(["Tarifas", "Recargos"], tablas.Select(t => t.Name));
        Assert.All(tablas, tabla =>
        {
            Assert.Equal("tarifas", tabla.Schema);
            var alta = Assert.Single(tabla.Columns, c => c.Name == "FechaCreacion");
            Assert.Equal("CURRENT_TIMESTAMP", alta.DefaultValueSql);
            Assert.True(Assert.Single(tabla.Columns, c => c.Name == "FechaActualizacion").IsNullable);
        });
        var relacion = Assert.Single(tablas[1].ForeignKeys);
        Assert.Equal("Tarifas", relacion.PrincipalTable);
        Assert.Equal(ReferentialAction.Restrict, relacion.OnDelete);
        Assert.Equal(3, tablas.Sum(t => t.CheckConstraints.Count));

        var modelo = migracion.TargetModel;
        Assert.Equal(tablas.Select(t => t.Name).Order(), modelo.GetEntityTypes().Select(t => t.GetTableName()).Order());
        var eliminadas = migracion.DownOperations.OfType<DropTableOperation>();
        Assert.Equal(["Recargos", "Tarifas"], eliminadas.Select(t => t.Name));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LaCargaInicialRespetaLosIdsReservadosYLosRangosExistentes(bool existe)
    {
        var tarifas = new Mock<IRepositorioEscritura<Tarifa>>();
        var recargos = new Mock<IRepositorioEscritura<Recargo>>();
        var unidad = new Mock<IUnidadDeTrabajo>();
        var agregados = new List<Recargo>();
        Tarifa[] versiones = existe ? [new(1, 42000, 3, 0, 1, 1500000, 0)] : [];
        Recargo[] anteriores = existe
            ? [new(1, 0, 100000, 0.03m, 10), new(2, 0, 10000, 0.1m, 2), new(2, 500000, 600000, 0.1m, 12)]
            : [];
        tarifas.Setup(r => r.AnyAsync(It.IsAny<ISpecification<Tarifa>>(), default))
            .ReturnsAsync((ISpecification<Tarifa> consulta, CancellationToken _) => consulta.Evaluate(versiones).Any());
        recargos.Setup(r => r.ListAsync(It.IsAny<ISpecification<Recargo, IdentificadorRecargoDto>>(), default))
            .ReturnsAsync((ISpecification<Recargo, IdentificadorRecargoDto> consulta, CancellationToken _) =>
                consulta.Evaluate(anteriores).ToList());
        recargos.Setup(r => r.Agregar(It.IsAny<Recargo>())).Callback<Recargo>(agregados.Add);

        await new DatosIniciales(tarifas.Object, recargos.Object, unidad.Object).CargarAsync();

        tarifas.Verify(r => r.Agregar(It.Is<Tarifa>(t => t.IdTarifa == 1 && t.PrecioBase == 45000)),
            existe ? Times.Never() : Times.Once());
        Assert.Equal(existe ? [3, 4, 5] : new[] { 1, 2, 3, 4, 5 }, agregados.Select(r => r.IdRecargo));
        Assert.Equal(1500000, agregados.Last().Hasta);
        unidad.Verify(u => u.GuardarCambiosAsync(default), Times.Once);
    }

    private static ServiceProvider CrearProveedor()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(Conexiones());
        return servicios.BuildServiceProvider();
    }

    private static IConfiguration Conexiones() => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?>
        {
            ["ConnectionStrings:Lectura"] = "Host=pruebas.invalid;Database=lectura",
            ["ConnectionStrings:Escritura"] = "Host=pruebas.invalid;Database=escritura"
        }).Build();
}

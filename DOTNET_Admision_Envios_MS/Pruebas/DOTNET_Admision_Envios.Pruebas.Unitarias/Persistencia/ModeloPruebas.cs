using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Persistencia;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using DOTNET_Admision_Envios.Persistencia.Migraciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Persistencia;

public class ModeloPruebas
{
    private static ServiceCollection Servicios(string? lectura, string? escritura)
    {
        var servicios = new ServiceCollection();
        servicios.AgregarPersistencia(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Lectura"] = lectura,
                ["ConnectionStrings:Escritura"] = escritura
            }).Build());
        return servicios;
    }

    [Theory]
    [InlineData(null, "Host=escritura", "Lectura")]
    [InlineData("Host=lectura", " ", "Escritura")]
    public void CadaContextoNecesitaSuPropiaConfiguracion(string? lectura, string? escritura, string nombre)
    {
        var error = Assert.Throws<InvalidOperationException>(() => Servicios(lectura, escritura));
        Assert.Contains("ConnectionStrings:" + nombre, error.Message);
    }

    [Fact]
    public async Task LaLecturaRechazaCambiosYLaEscrituraMantienePendienteLaEntidad()
    {
        using var servicios = Servicios("Host=lectura.invalid", "Host=escritura.invalid").BuildServiceProvider();
        using var alcance = servicios.CreateScope();
        var proveedor = alcance.ServiceProvider;
        var lectura = proveedor.GetRequiredService<ContextoLectura>();
        var escritura = proveedor.GetRequiredService<ContextoEscritura>();
        Assert.Equal("Host=lectura.invalid", lectura.Database.GetConnectionString());
        Assert.Equal("Host=escritura.invalid", escritura.Database.GetConnectionString());
        Assert.Equal(QueryTrackingBehavior.NoTracking, lectura.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => lectura.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => lectura.SaveChangesAsync());
        var ciudad = new Ciudad("11001", "Bogotá");
        proveedor.GetRequiredService<IRepositorioEscritura<Ciudad>>().Agregar(ciudad);
        Assert.Same(ciudad, Assert.Single(escritura.Ciudades.Local));
        Assert.Empty(lectura.Ciudades.Local);
        Assert.False(proveedor.GetRequiredService<IRepositorioLectura<Ciudad>>() is IRepositorioEscritura<Ciudad>);
    }

    [Fact]
    public void ElModeloConservaLasReferenciasHistoricasYCoincideConLaUltimaMigracion()
    {
        using var bd = new ContextoEscritura(new DbContextOptionsBuilder<ContextoEscritura>()
            .UseNpgsql("Host=local.invalid").Options);
        var guia = bd.Guias.EntityType;
        Assert.Equal("admision", guia.GetSchema());
        Assert.Equal("Guias", guia.GetTableName());
        Assert.Equal("DetalleCobro", guia.FindNavigation(nameof(Envio.Cobro))!.TargetEntityType.GetTableName());
        Assert.Equal("Guias", guia.FindNavigation(nameof(Envio.Paquete))!.TargetEntityType.GetTableName());
        Assert.Equal(2, guia.GetForeignKeys().Count());
        Assert.All(guia.GetForeignKeys().Concat(bd.HistorialCliente.EntityType.GetForeignKeys()),
            clave => Assert.Equal(DeleteBehavior.Restrict, clave.DeleteBehavior));
        var clave = Assert.Single(guia.FindPrimaryKey()!.Properties);
        Assert.Equal(ValueGenerated.Never, clave.ValueGenerated);
        Assert.Equal(19, clave.GetMaxLength());
        Assert.False(bd.Database.HasPendingModelChanges());
        var instantanea = bd.GetService<IMigrationsAssembly>().ModelSnapshot!.Model;
        var final = new NumeroGuiaComoTexto().TargetModel;
        var inicial = new InicialAdmision().TargetModel;
        static Type TipoDeGuia(IModel modelo) =>
            modelo.FindEntityType(typeof(Envio).FullName!)!.FindProperty(nameof(Envio.NumeroGuia))!.ClrType;
        Assert.Equal(typeof(long), TipoDeGuia(inicial));
        Assert.Equal(typeof(string), TipoDeGuia(final));
        Assert.Equal(TipoDeGuia(final), TipoDeGuia(instantanea));
    }

    [Fact]
    public void LaMigracionInicialCreaIndicesUnicosYRetiraPrimeroLasTablasDependientes()
    {
        var cambio = new InicialAdmision();
        var tablas = cambio.UpOperations.OfType<CreateTableOperation>().ToArray();
        var eliminar = cambio.DownOperations.OfType<DropTableOperation>().Select(t => t.Name).ToList();
        Assert.Equal(tablas.Select(t => t.Name).Order(), eliminar.Order());
        Assert.All(tablas.SelectMany(t => t.ForeignKeys), relacion =>
            Assert.True(eliminar.IndexOf(relacion.Table) < eliminar.IndexOf(relacion.PrincipalTable)));
        var indices = cambio.UpOperations.OfType<CreateIndexOperation>().Where(i => i.IsUnique);
        Assert.Contains(indices, i => i.Table == "Clientes" && i.Columns.SequenceEqual(["TipoDocumento", "Documento"]));
        Assert.Contains(indices, i => i.Table == "Consecutivos" && i.Columns.SequenceEqual(["TipoDocumento"]));
    }

    [Fact]
    public void CambiarElTipoDeGuiaEsReversibleYSinPerderElVinculoConElCobro()
    {
        var cambio = new NumeroGuiaComoTexto();
        foreach (var operaciones in new[] { cambio.UpOperations, cambio.DownOperations })
        {
            var anterior = Assert.IsType<DropForeignKeyOperation>(operaciones.First());
            var nueva = Assert.IsType<AddForeignKeyOperation>(operaciones.Last());
            Assert.Equal(anterior.Name, nueva.Name);
            Assert.Equal("DetalleCobro", nueva.Table);
            Assert.Equal("Guias", nueva.PrincipalTable);
            Assert.Equal("NumeroGuia", Assert.Single(nueva.Columns));
            Assert.Equal(ReferentialAction.Cascade, nueva.OnDelete);
        }
        var columnas = cambio.UpOperations.OfType<AlterColumnOperation>().ToArray();
        Assert.Equal(["DetalleCobro", "Guias"], columnas.Select(c => c.Table).Order());
        var revertir = Assert.Single(cambio.DownOperations.OfType<SqlOperation>());
        foreach (var columna in columnas)
        {
            Assert.Equal(typeof(long), columna.OldColumn.ClrType);
            Assert.Equal(typeof(string), columna.ClrType);
            Assert.Equal(19, columna.MaxLength);
            Assert.Contains($"admision.\"{columna.Table}\" ALTER COLUMN \"NumeroGuia\" TYPE bigint", revertir.Sql);
        }
    }
}

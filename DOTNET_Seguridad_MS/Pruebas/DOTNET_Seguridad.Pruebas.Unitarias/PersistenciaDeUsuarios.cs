using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using DOTNET_Seguridad.Persistencia;
using DOTNET_Seguridad.Persistencia.Contextos;
using DOTNET_Seguridad.Persistencia.Migraciones;
using DOTNET_Seguridad.Persistencia.Opciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class PersistenciaDeUsuarios
{
    private static ConfigurationManager Configuracion() => new()
    {
        ["ConnectionStrings:Lectura"] = "Host=lectura.invalid;Database=seguridad",
        ["ConnectionStrings:Escritura"] = "Host=escritura.invalid;Database=seguridad"
    };

    private static ServiceProvider CrearServicios() =>
        new ServiceCollection().AgregarPersistencia(Configuracion()).BuildServiceProvider();

    [Theory]
    [InlineData("Lectura")]
    [InlineData("Escritura")]
    public void ExigeLaConexionDeCadaContexto(string nombre)
    {
        var configuracion = Configuracion();
        configuracion[$"ConnectionStrings:{nombre}"] = " ";

        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarPersistencia(configuracion));

        Assert.Contains($"ConnectionStrings:{nombre}", error.Message);
    }

    [Fact]
    public async Task LaLecturaNoRastreaLosUsuariosNiPermiteGuardarCambios()
    {
        using var servicios = CrearServicios();
        var lectura = servicios.GetRequiredService<ContextoLectura>();

        Assert.Contains("lectura.invalid", lectura.Database.GetConnectionString());
        Assert.NotSame(servicios.GetRequiredService<IRepositorioLectura<Usuario>>(),
            servicios.GetRequiredService<IRepositorioEscritura<Usuario>>());
        Assert.Equal(QueryTrackingBehavior.NoTracking, lectura.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => lectura.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => lectura.SaveChangesAsync());
    }

    [Fact]
    public void ResuelveLasOpcionesDeCargaInicialPorRol()
    {
        var configuracion = Configuracion();
        configuracion["Operador:Usuario"] = "ana";
        configuracion["Consulta:Usuario"] = "luz";
        using var servicios = new ServiceCollection().AgregarPersistencia(configuracion).BuildServiceProvider();

        Assert.Equal("ana", servicios.GetRequiredKeyedService<OpcionesCuenta>(RolUsuario.Operador).Usuario);
        Assert.Equal("luz", servicios.GetRequiredKeyedService<OpcionesCuenta>(RolUsuario.Consulta).Usuario);
    }

    [Fact]
    public void ElRepositorioPreparaLaInsercionEnLaUnidadDeTrabajoSinPersistirla()
    {
        using var servicios = CrearServicios();
        var escritura = servicios.GetRequiredService<ContextoEscritura>();
        var usuario = new Usuario("ana", "ejemplo");

        servicios.GetRequiredService<IRepositorioEscritura<Usuario>>().Agregar(usuario);

        Assert.Contains("escritura.invalid", escritura.Database.GetConnectionString());
        Assert.Same(escritura, servicios.GetRequiredService<IUnidadDeTrabajo>());
        Assert.Same(usuario, Assert.Single(escritura.Usuarios.Local));
        Assert.Equal(EntityState.Added, escritura.Entry(usuario).State);
        Assert.Equal(default, usuario.FechaCreacion);
        Assert.Null(usuario.FechaActualizacion);
    }

    [Fact]
    public void MapeaElRolComoTextoYDejaLasFechasACargoDeLaBaseDeDatos()
    {
        using var servicios = CrearServicios();
        var contexto = servicios.GetRequiredService<ContextoEscritura>();
        var usuario = contexto.Model.FindEntityType(typeof(Usuario))!;

        Assert.Equal("seguridad", usuario.GetSchema());
        Assert.Equal("Usuarios", usuario.GetTableName());
        Assert.Equal(ValueGenerated.Never, Assert.Single(usuario.FindPrimaryKey()!.Properties).ValueGenerated);
        var indice = Assert.Single(usuario.GetIndexes());
        Assert.True(indice.IsUnique);
        Assert.Equal("Usuario", Assert.Single(indice.Properties).GetColumnName());
        var rol = usuario.FindProperty(nameof(Usuario.Rol))!;
        Assert.False(rol.IsNullable);
        Assert.Equal("Consulta", rol.GetTypeMapping().Converter!.ConvertToProvider(RolUsuario.Consulta));
        Assert.Equal("CURRENT_TIMESTAMP", usuario.FindProperty(nameof(Usuario.FechaCreacion))!.GetDefaultValueSql());
        Assert.Equal(ValueGenerated.OnAddOrUpdate, usuario.FindProperty(nameof(Usuario.FechaActualizacion))!.ValueGenerated);
    }

    [Fact]
    public void LaMigracionInicialProtegeLaUnicidadDelUsuarioYSePuedeRevertir()
    {
        var migracion = new CrearUsuarios();
        var tabla = Assert.Single(migracion.UpOperations.OfType<CreateTableOperation>());
        var indice = Assert.Single(migracion.UpOperations.OfType<CreateIndexOperation>());

        Assert.Equal("seguridad", tabla.Schema);
        Assert.Equal("Usuarios", tabla.Name);
        Assert.Equal("IdUsuario", Assert.Single(tabla.PrimaryKey!.Columns));
        Assert.False(Assert.Single(tabla.Columns, c => c.Name == "HashClave").IsNullable);
        Assert.Equal(tabla.Name, indice.Table);
        Assert.True(indice.IsUnique);
        Assert.Equal("Usuario", Assert.Single(indice.Columns));
        var eliminar = Assert.Single(migracion.DownOperations.OfType<DropTableOperation>());
        Assert.Equal((tabla.Schema, tabla.Name), (eliminar.Schema, eliminar.Name));
    }

    [Fact]
    public void LaMigracionConservaLosOperadoresSinOtorgarEseRolALasAltasPosteriores()
    {
        var migracion = new AgregarRolUsuario();
        var agregar = Assert.IsType<AddColumnOperation>(migracion.UpOperations[0]);
        var ajustar = Assert.IsType<AlterColumnOperation>(migracion.UpOperations[1]);

        Assert.Equal("Rol", agregar.Name);
        Assert.Equal("Operador", agregar.DefaultValue);
        Assert.Equal(agregar.Name, ajustar.Name);
        Assert.False(ajustar.IsNullable);
        Assert.Null(ajustar.DefaultValue);
        Assert.Equal("Rol", Assert.IsType<DropColumnOperation>(Assert.Single(migracion.DownOperations)).Name);
    }

    [Fact]
    public void ElModeloGuardadoCoincideConLaUltimaMigracionYConservaElRolObligatorio()
    {
        using var servicios = CrearServicios();
        var contexto = servicios.GetRequiredService<ContextoEscritura>();
        var instantanea = contexto.GetService<IMigrationsAssembly>().ModelSnapshot!.Model;
        var inicial = Assert.Single(new CrearUsuarios().TargetModel.GetEntityTypes());
        var ultimo = Assert.Single(new AgregarRolUsuario().TargetModel.GetEntityTypes());
        var actual = Assert.Single(instantanea.GetEntityTypes());

        Assert.Null(inicial.FindProperty("Rol"));
        Assert.False(ultimo.FindProperty("Rol")!.IsNullable);
        Assert.Equal(ultimo.GetProperties().Select(p => (p.Name, p.GetColumnType(), p.IsNullable)),
            actual.GetProperties().Select(p => (p.Name, p.GetColumnType(), p.IsNullable)));
    }
}

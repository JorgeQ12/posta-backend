using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Especificaciones.Sesion;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using DOTNET_Seguridad.Persistencia;
using DOTNET_Seguridad.Persistencia.Contextos;
using DOTNET_Seguridad.Persistencia.Inicializacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Integracion;

public class PersistenciaPruebas
{
    [Theory]
    [InlineData("Lectura")]
    [InlineData("Escritura")]
    public void AmbasConexionesSonObligatorias(string faltante)
    {
        var configuracion = Configuracion();
        configuracion[$"ConnectionStrings:{faltante}"] = null;

        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AgregarPersistencia(configuracion));

        Assert.Contains($"ConnectionStrings:{faltante}", error.Message);
    }

    [Fact]
    public async Task CadaContextoUsaSuConexionYSoloEscrituraAdministraMigraciones()
    {
        var configuracion = Configuracion();
        await using var proveedor = new ServiceCollection()
            .AgregarPersistencia(configuracion)
            .BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var lectura = servicios.GetRequiredService<ContextoLectura>();
        var escritura = servicios.GetRequiredService<ContextoEscritura>();

        Assert.Equal(configuracion.GetConnectionString("Lectura"), lectura.Database.GetConnectionString());
        Assert.Equal(configuracion.GetConnectionString("Escritura"), escritura.Database.GetConnectionString());
        Assert.Empty(lectura.Database.GetMigrations());
        Assert.NotEmpty(escritura.Database.GetMigrations());
        Assert.Same(escritura, servicios.GetRequiredService<IUnidadDeTrabajo>());
        Assert.Equal(QueryTrackingBehavior.NoTracking, lectura.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => lectura.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => lectura.SaveChangesAsync());
    }

    [Fact]
    public async Task LaMigracionConservaLosOperadoresYExigeElRolEnAltasPosteriores()
    {
        await using var proveedor = new ServiceCollection()
            .AgregarPersistencia(Configuracion())
            .BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();

        var migrador = contexto.GetService<IMigrator>();
        var cambios = migrador.GenerateScript("20261220203227_CrearUsuarios", "20261220223130_AgregarRolUsuario");

        Assert.Contains("ADD \"Rol\" text NOT NULL DEFAULT 'Operador'", cambios);
        Assert.Contains("ALTER COLUMN \"Rol\" DROP DEFAULT", cambios);
        Assert.DoesNotContain("DROP TABLE", cambios);
        Assert.False(contexto.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task SinCuentaDeConsultaSoloSeCreaElOperador()
    {
        using var api = new ApiSeguridad { UsuarioConsulta = "", ClaveConsulta = "" };
        await using var alcance = api.Services.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;

        await servicios.GetRequiredService<DatosIniciales>().CrearUsuariosAsync();
        var cuenta = await servicios.GetRequiredService<ContextoLectura>().Usuarios.SingleAsync();

        Assert.Equal("ana", cuenta.NombreUsuario);
        Assert.Equal(RolUsuario.Operador, cuenta.Rol);
    }

    [Theory]
    [InlineData("luis", "", "Consulta:Clave")]
    [InlineData("", "clave-de-prueba", "Consulta:Usuario")]
    [InlineData(" ana ", "clave-de-prueba", "diferentes")]
    public async Task SiLaConfiguracionDeConsultaEsInvalidaNoSeGuardaNingunaCuenta(
        string nombre, string clave, string mensaje)
    {
        using var api = new ApiSeguridad { UsuarioConsulta = nombre, ClaveConsulta = clave };
        await using var alcance = api.Services.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var inicio = servicios.GetRequiredService<DatosIniciales>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => inicio.CrearUsuariosAsync());

        Assert.Contains(mensaje, error.Message);
        Assert.False(await servicios.GetRequiredService<ContextoLectura>().Usuarios.AnyAsync());
    }

    [Fact]
    public async Task SoloLaUnidadDeTrabajoConfirmaElAltaDelUsuario()
    {
        using var api = new ApiSeguridad();
        await using var alcance = api.Services.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var escritura = servicios.GetRequiredService<IRepositorioEscritura<Usuario>>();
        var lectura = servicios.GetRequiredService<IRepositorioLectura<Usuario>>();
        var unidad = servicios.GetRequiredService<IUnidadDeTrabajo>();
        var consulta = new CredencialPorNombreEspecificacion("bea");

        escritura.Agregar(new Usuario("bea", "hash-de-prueba"));
        Assert.Null(await lectura.SingleOrDefaultAsync(consulta));

        Assert.Equal(1, await unidad.GuardarCambiosAsync());
        Assert.True(await escritura.AnyAsync(new UsuarioPorNombreEspecificacion("bea")));
        var credencial = await lectura.SingleOrDefaultAsync(consulta);
        Assert.Equal("bea", credencial?.NombreUsuario);
        Assert.Equal(RolUsuario.Consulta, credencial?.Rol);
        Assert.Empty(servicios.GetRequiredService<ContextoLectura>().ChangeTracker.Entries());
    }

    private static ConfigurationManager Configuracion() => new()
    {
        ["ConnectionStrings:Lectura"] = "Host=lector",
        ["ConnectionStrings:Escritura"] = "Host=escritor"
    };
}

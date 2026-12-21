using Ardalis.Specification;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using DOTNET_Seguridad.Persistencia.Inicializacion;
using DOTNET_Seguridad.Persistencia.Opciones;
using Moq;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class CargaInicial
{
    private readonly List<Usuario> usuarios = [];
    private readonly Mock<IUnidadDeTrabajo> unidad = new();
    private readonly Mock<IServicioClaves> claves = new();

    private DatosIniciales Configurar(OpcionesCuenta operador, OpcionesCuenta? consulta = null)
    {
        var escritura = new Mock<IRepositorioEscritura<Usuario>>(MockBehavior.Strict);
        escritura.Setup(r => r.AnyAsync(It.IsAny<ISpecification<Usuario>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ISpecification<Usuario> filtro, CancellationToken _) => filtro.Evaluate(usuarios).Any());
        escritura.Setup(r => r.Agregar(It.IsAny<Usuario>())).Callback<Usuario>(usuarios.Add);
        claves.Setup(c => c.GenerarHash(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string nombre, string _) => $"hash-{nombre}");
        return new DatosIniciales(escritura.Object, unidad.Object, operador, consulta ?? new(), claves.Object);
    }

    [Fact]
    public async Task CreaSoloElOperadorSiNoSeConfiguroUnaCuentaDeConsulta()
    {
        var datos = Configurar(new() { Usuario = " ana ", Clave = "prueba" });
        using var cancelacion = new CancellationTokenSource();

        await datos.CrearUsuariosAsync(cancelacion.Token);

        var usuario = Assert.Single(usuarios);
        Assert.Equal("ana", usuario.NombreUsuario);
        Assert.Equal(RolUsuario.Operador, usuario.Rol);
        Assert.Equal("hash-ana", usuario.HashClave);
        claves.Verify(c => c.GenerarHash("ana", "prueba"), Times.Once);
        unidad.Verify(u => u.GuardarCambiosAsync(cancelacion.Token), Times.Once);
    }

    [Fact]
    public async Task ConservaLaCuentaExistenteSinPedirSuClaveYEvitaDuplicarLaDeConsulta()
    {
        usuarios.Add(new Usuario("ana", "original", RolUsuario.Operador));
        var datos = Configurar(new() { Usuario = "ana" }, new() { Usuario = "luz", Clave = "ejemplo" });

        await datos.CrearUsuariosAsync();
        await datos.CrearUsuariosAsync();

        Assert.Equal(2, usuarios.Count);
        Assert.Equal("original", usuarios[0].HashClave);
        Assert.Equal("luz", usuarios[1].NombreUsuario);
        Assert.Equal(RolUsuario.Consulta, usuarios[1].Rol);
        claves.Verify(c => c.GenerarHash("luz", "ejemplo"), Times.Once);
        claves.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(" ", "prueba", null, null, "Operador:Usuario")]
    [InlineData("ana", " ", null, null, "Operador:Clave")]
    [InlineData("ana", "prueba", " ANA ", "otra", "deben ser diferentes")]
    [InlineData("ana", "prueba", "", "otra", "Consulta:Usuario")]
    [InlineData("ana", "prueba", "luz", null, "Consulta:Clave")]
    public async Task DescartaLaCargaSiLaConfiguracionEsInconsistente(
        string operador, string clave, string? consulta, string? claveConsulta, string motivo)
    {
        var datos = Configurar(new() { Usuario = operador, Clave = clave },
            new() { Usuario = consulta ?? "", Clave = claveConsulta });

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => datos.CrearUsuariosAsync());

        Assert.Contains(motivo, error.Message);
        unidad.VerifyNoOtherCalls();
    }
}

using Ardalis.Specification;
using DOTNET_Seguridad.Aplicacion;
using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.CerrarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class CasosDeSesion
{
    private readonly Mock<IRepositorioLectura<Usuario>> usuarios = new(MockBehavior.Strict);
    private readonly Mock<IServicioClaves> claves = new(MockBehavior.Strict);
    private readonly Mock<IEmisorToken> emisor = new(MockBehavior.Strict);
    private readonly Mock<ISesionActual> sesion = new(MockBehavior.Strict);

    private ServiceProvider CrearServicios() => new ServiceCollection().AgregarAplicacion()
        .AddSingleton(usuarios.Object).AddSingleton(claves.Object)
        .AddSingleton(emisor.Object).AddSingleton(sesion.Object)
        .BuildServiceProvider();

    [Fact]
    public async Task LaValidacionInformaAmbosCamposAntesDeConsultarCredenciales()
    {
        using var servicios = CrearServicios();

        var resultado = await servicios.GetRequiredService<ISender>().Send(new IniciarSesionComando());

        Assert.False(resultado.EsCorrecto);
        Assert.Equal(TipoError.Validacion, resultado.Error.Tipo);
        Assert.Equal("Ingresa el usuario.", Assert.Single(resultado.Error.Campos!["Usuario"]));
        Assert.Equal("Ingresa la contraseña.", Assert.Single(resultado.Error.Campos["Clave"]));
        usuarios.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BuscaElNombreSinEspaciosYAbreLaSesionConElTokenDelUsuarioEncontrado()
    {
        using var cancelacion = new CancellationTokenSource();
        var cuenta = new Usuario("ana", "hash-prueba", RolUsuario.Operador);
        usuarios.Setup(r => r.SingleOrDefaultAsync(
                It.IsAny<ISingleResultSpecification<Usuario, CredencialUsuarioDto>>(), cancelacion.Token))
            .ReturnsAsync((ISingleResultSpecification<Usuario, CredencialUsuarioDto> filtro, CancellationToken _) =>
                filtro.Evaluate([new Usuario("ana2", "otro"), cuenta]).SingleOrDefault());
        claves.Setup(c => c.EsValida(It.Is<CredencialUsuarioDto>(x => x.HashClave == cuenta.HashClave),
            " clave de prueba ")).Returns(true);
        var token = new TokenSesionDto("sesion", DateTime.UtcNow.AddMinutes(5), "Operador", ["ventas.leer"]);
        emisor.Setup(e => e.Emitir(cuenta.IdUsuario, cuenta.NombreUsuario, cuenta.Rol)).Returns(token);
        sesion.Setup(s => s.Iniciar(token));
        using var servicios = CrearServicios();

        var resultado = await servicios.GetRequiredService<ISender>().Send(
            new IniciarSesionComando { Usuario = " ana ", Clave = " clave de prueba " }, cancelacion.Token);

        Assert.Equal("ana", resultado.Valor.Usuario);
        Assert.Equal(token.ExpiraEnUtc, resultado.Valor.ExpiraEnUtc);
        Assert.Equal("Operador", resultado.Valor.Rol);
        Assert.Equal(["ventas.leer"], resultado.Valor.Permisos);
        sesion.Verify(s => s.Iniciar(token), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RechazaLasCredencialesSinRevelarSiExisteLaCuenta(bool existe)
    {
        var cuenta = existe ? new CredencialUsuarioDto(Guid.NewGuid(), "ana", "hash", RolUsuario.Consulta) : null;
        usuarios.Setup(r => r.SingleOrDefaultAsync(
            It.IsAny<ISingleResultSpecification<Usuario, CredencialUsuarioDto>>(), default)).ReturnsAsync(cuenta);
        claves.Setup(c => c.EsValida(cuenta, "otra")).Returns(false);
        var manejador = new IniciarSesionManejador(usuarios.Object, claves.Object, emisor.Object, sesion.Object);

        var resultado = await manejador.Handle(new IniciarSesionComando { Usuario = "ana", Clave = "otra" }, default);

        Assert.Equal(new Error(TipoError.NoAutorizado, "Acceso denegado", "Revisa tu usuario y contraseña."), resultado.Error);
        claves.Verify(c => c.EsValida(cuenta, "otra"), Times.Once);
        emisor.VerifyNoOtherCalls();
        sesion.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ConsultaLaSesionVigenteYDelegaSuCierreUnaVez()
    {
        var actual = new ConsultarSesionRespuesta("ana", DateTime.UtcNow.AddMinutes(5), "Consulta", ["ventas.leer"]);
        sesion.Setup(s => s.Consultar()).Returns(actual);
        sesion.Setup(s => s.Cerrar());

        var consulta = await new ConsultarSesionManejador(sesion.Object).Handle(new ConsultarSesionConsulta(), default);
        var cierre = await new CerrarSesionManejador(sesion.Object).Handle(new CerrarSesionComando(), default);

        Assert.Equal(actual, consulta.Valor);
        Assert.Equal(Unit.Value, cierre.Valor);
        sesion.Verify(s => s.Cerrar(), Times.Once);
    }
}

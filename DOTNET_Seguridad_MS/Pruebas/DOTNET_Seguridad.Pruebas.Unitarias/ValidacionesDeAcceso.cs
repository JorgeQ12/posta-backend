using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Consultas.ConsultarSesion;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Aplicacion.Comunes.Modelos;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Autorizacion;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Modelos;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class ValidacionesDeAcceso
{
    [Theory]
    [InlineData("", "mi-clave", "Usuario")]
    [InlineData("   ", "mi-clave", "Usuario")]
    [InlineData("ana", "", "Clave")]
    [InlineData("ana", "   ", "Clave")]
    public void RechazaCredencialesIncompletas(string usuario, string clave, string campo)
    {
        var solicitud = new IniciarSesionComando { Usuario = usuario, Clave = clave };

        var resultado = new IniciarSesionValidador().Validate(solicitud);

        Assert.Equal(campo, Assert.Single(resultado.Errors).PropertyName);
    }

    [Theory]
    [InlineData(" ", "hash")]
    [InlineData("ana", "")]
    public void NoSePuedeCrearUnUsuarioSinNombreOHash(string nombre, string hash)
    {
        Assert.Throws<ArgumentException>(() => new Usuario(nombre, hash));
    }

    [Fact]
    public void NormalizaElNombreDelUsuarioSinModificarElHash()
    {
        var usuario = new Usuario("  ana  ", "hash-de-prueba");

        Assert.NotEqual(Guid.Empty, usuario.IdUsuario);
        Assert.Equal("ana", usuario.NombreUsuario);
        Assert.Equal("hash-de-prueba", usuario.HashClave);
        Assert.Equal(RolUsuario.Consulta, usuario.Rol);
    }

    [Fact]
    public void ElRegistroDeEnviosEsExclusivoDelOperador()
    {
        string[] lectura = ["envios.leer", "ventas.leer", "tarifas.leer"];

        Assert.Equal(lectura, Permisos.Para(RolUsuario.Consulta));
        Assert.Equal([.. lectura, "envios.registrar", "tarifas.editar"], Permisos.Para(RolUsuario.Operador));
    }

    [Fact]
    public void RechazaUnRolDesconocido()
    {
        const RolUsuario invalido = (RolUsuario)99;

        Assert.Throws<ArgumentOutOfRangeException>(() => new Usuario("ana", "hash", invalido));
        Assert.Throws<ArgumentOutOfRangeException>(() => Permisos.Para(invalido));
    }

    [Fact]
    public async Task LaConsultaSinSesionNoEntregaDatosDelUsuario()
    {
        var manejador = new ConsultarSesionManejador(new SesionAusente());
        var resultado = await manejador.Handle(new ConsultarSesionConsulta(), default);

        Assert.False(resultado.EsCorrecto);
        Assert.Equal(TipoError.NoAutorizado, resultado.Error.Tipo);
        Assert.Throws<InvalidOperationException>(() => resultado.Valor);
    }

    private sealed class SesionAusente : ISesionActual
    {
        public ConsultarSesionRespuesta? Consultar() => null;
        public void Iniciar(TokenSesionDto token) => throw new NotSupportedException();
        public void Cerrar() => throw new NotSupportedException();
    }
}

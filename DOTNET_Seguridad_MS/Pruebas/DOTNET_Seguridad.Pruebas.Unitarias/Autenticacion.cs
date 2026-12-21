using System.Security.Claims;
using System.Security.Cryptography;
using DOTNET_Seguridad.Api.Seguridad;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Autenticacion;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Autorizacion;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public sealed class ServiciosAutenticacion : IDisposable
{
    private readonly DirectoryInfo directorio = Directory.CreateTempSubdirectory("posta-unitarias-");
    private string Privada => Path.Combine(directorio.FullName, "privada.pem");
    private string Publica => Path.Combine(directorio.FullName, "publica.pem");

    public ServiceProvider Proveedor { get; }

    public ServiciosAutenticacion()
    {
        using var rsa = RSA.Create(2048);
        File.WriteAllText(Privada, rsa.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(Publica, rsa.ExportSubjectPublicKeyInfoPem());
        var configuracion = Configuracion();
        var servicios = new ServiceCollection().AddLogging().AgregarAutenticacion(configuracion);
        servicios.AgregarSeguridadApi(configuracion);
        Proveedor = servicios.BuildServiceProvider();
    }

    public ConfigurationManager Configuracion() => new()
    {
        ["OrigenPermitido"] = "https://portal.example",
        ["Jwt:ClavePrivada"] = Privada,
        ["Jwt:ClavePublica"] = Publica,
        ["Jwt:Emisor"] = "emisor-pruebas",
        ["Jwt:DuracionMinutos"] = "7"
    };

    public void Dispose()
    {
        Proveedor.Dispose();
        File.Delete(Privada);
        File.Delete(Publica);
        directorio.Delete();
    }
}

public class Autenticacion(ServiciosAutenticacion servicios) : IClassFixture<ServiciosAutenticacion>
{
    private static readonly AuthenticationScheme Esquema = new("Bearer", null, typeof(JwtBearerHandler));

    private JwtBearerOptions Opciones =>
        servicios.Proveedor.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(Esquema.Name);

    [Theory]
    [InlineData(null, null)]
    [InlineData("Jwt:ClavePrivada", "")]
    [InlineData("Jwt:ClavePublica", "")]
    [InlineData("Jwt:Emisor", " ")]
    [InlineData("Jwt:DuracionMinutos", "0")]
    public void RechazaFaltantesDeConfiguracionAntesDeEmitirTokens(string? campo, string? valor)
    {
        var configuracion = campo is null ? new ConfigurationManager() : servicios.Configuracion();
        if (campo is not null) configuracion[campo] = valor;

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AgregarAutenticacion(configuracion));
    }

    [Fact]
    public void VerificaElHashSoloParaLaCuentaYLaClaveCorrespondientes()
    {
        var servicio = servicios.Proveedor.GetRequiredService<IServicioClaves>();
        var clave = Guid.NewGuid().ToString();
        var hash = servicio.GenerarHash("ana", clave);
        var usuario = new CredencialUsuarioDto(Guid.NewGuid(), "ana", hash, RolUsuario.Consulta);

        Assert.NotEqual(clave, hash);
        Assert.True(servicio.EsValida(usuario, clave));
        Assert.False(servicio.EsValida(usuario, "otra"));
        Assert.False(servicio.EsValida(null, clave));
    }

    [Theory]
    [InlineData(RolUsuario.Consulta)]
    [InlineData(RolUsuario.Operador)]
    public async Task LaFirmaElVencimientoYLosPermisosCoincidenConLaSesion(RolUsuario rol)
    {
        var id = Guid.NewGuid();
        var emisor = servicios.Proveedor.GetRequiredService<IEmisorToken>();
        var token = emisor.Emitir(id, "ana", rol);
        var opciones = Opciones;

        var validacion = await new JsonWebTokenHandler().ValidateTokenAsync(token.Valor, opciones.TokenValidationParameters);

        Assert.True(validacion.IsValid);
        var jwt = Assert.IsType<JsonWebToken>(validacion.SecurityToken);
        Assert.Equal("emisor-pruebas", jwt.Issuer);
        Assert.Equal(["admision", "seguridad", "tarifas"], jwt.Audiences.Order());
        Assert.Equal(id.ToString(), jwt.Subject);
        Assert.Equal("ana", validacion.ClaimsIdentity.Name);
        Assert.Equal(rol.ToString(), token.Rol);
        Assert.Equal(token.Rol, validacion.ClaimsIdentity.FindFirst("rol")?.Value);
        Assert.Equal(Permisos.Para(rol), token.Permisos);
        Assert.Equal(token.Permisos, validacion.ClaimsIdentity.FindAll("permiso").Select(c => c.Value));
        Assert.Equal(jwt.ValidFrom.AddMinutes(7), jwt.ValidTo);
        Assert.Equal(token.ExpiraEnUtc, jwt.ValidTo);
        Assert.False(opciones.SaveToken);
        Assert.False(opciones.IncludeErrorDetails);
        Assert.Equal(TimeSpan.Zero, opciones.TokenValidationParameters.ClockSkew);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LaApiLeeElTokenDesdeLaCookieDeSesion(bool hayCookie)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Authorization = "Bearer otro";
        if (hayCookie) http.Request.Headers.Cookie = "__Host-sesion=sesion-prueba";
        var evento = new MessageReceivedContext(http, Esquema, Opciones);

        await evento.Options.Events.MessageReceived(evento);

        Assert.Equal(hayCookie ? "sesion-prueba" : null, evento.Token);
        if (!hayCookie) Assert.True(evento.Result?.None);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("invalido", false)]
    [InlineData("00000000-0000-0000-0000-000000000000", false)]
    [InlineData("6bde23fc-55aa-4812-b119-606377272874", true)]
    public async Task LaSesionRequiereUnIdentificadorDeUsuarioValido(string? sujeto, bool valido)
    {
        var evento = new TokenValidatedContext(new DefaultHttpContext(), Esquema, Opciones);
        if (sujeto is not null)
        {
            var identidad = new ClaimsIdentity();
            if (sujeto.Length > 0) identidad.AddClaim(new Claim("sub", sujeto));
            evento.Principal = new ClaimsPrincipal(identidad);
        }

        await evento.Options.Events.TokenValidated(evento);

        if (valido) Assert.Null(evento.Result);
        else Assert.NotNull(evento.Result?.Failure);
    }
}

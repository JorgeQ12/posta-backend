using System.Security.Claims;
using DOTNET_Seguridad.Api.Seguridad;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.CasosDeUso.Sesion.Comandos.IniciarSesion.Dtos;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Moq;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Unitarias;

public class SesionDeNavegador
{
    private const string Origen = "https://portal.example";

    private static ServiceProvider CrearServicios(HttpContext? contexto)
    {
        var servicios = new ServiceCollection();
        servicios.AddSingleton(Mock.Of<IHttpContextAccessor>(a => a.HttpContext == contexto));
        servicios.AgregarSeguridadApi(new ConfigurationManager { ["OrigenPermitido"] = Origen });
        return servicios.BuildServiceProvider();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://portal.example")]
    [InlineData("https://portal.example/ruta")]
    public void RechazaUnOrigenAusenteInseguroOConRuta(string? origen)
    {
        var configuracion = new ConfigurationManager { ["OrigenPermitido"] = origen };
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AgregarSeguridadApi(configuracion));
    }

    [Fact]
    public void RestringeLaPoliticaAlPortalYProtegeLasRutasPorDefecto()
    {
        using var servicios = CrearServicios(null);
        var opciones = servicios.GetRequiredService<IOptions<CorsOptions>>().Value;
        var politica = opciones.GetPolicy(opciones.DefaultPolicyName)!;

        Assert.Equal(Origen, Assert.Single(politica.Origins));
        Assert.Equal(["GET", "POST", "DELETE"], politica.Methods);
        Assert.Equal("Content-Type", Assert.Single(politica.Headers));
        Assert.True(politica.SupportsCredentials);
        var acceso = servicios.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        Assert.NotNull(acceso.FallbackPolicy);
        Assert.Throws<InvalidOperationException>(() => servicios.GetRequiredService<ISesionActual>().Consultar());
    }

    [Fact]
    public void ElInicioYElCierreUsanLaMismaCookieSeguraConVencimientosDiferentes()
    {
        var contexto = new DefaultHttpContext();
        using var servicios = CrearServicios(contexto);
        var sesion = servicios.GetRequiredService<ISesionActual>();
        var vence = DateTimeOffset.FromUnixTimeSeconds(2000000000);

        sesion.Iniciar(new TokenSesionDto("valor-prueba", vence.UtcDateTime, "Consulta", []));
        sesion.Cerrar();

        var cookies = SetCookieHeaderValue.ParseList(contexto.Response.Headers.SetCookie.ToArray()!);
        Assert.Equal(2, cookies.Count);
        Assert.All(cookies, cookie =>
        {
            Assert.Equal("__Host-sesion", cookie.Name.Value);
            Assert.Equal("/", cookie.Path.Value);
            Assert.False(cookie.Domain.HasValue);
            Assert.True(cookie.Secure);
            Assert.True(cookie.HttpOnly);
            Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Strict, cookie.SameSite);
        });
        Assert.Equal("valor-prueba", cookies[0].Value.Value);
        Assert.Equal(vence, cookies[0].Expires);
        Assert.Equal("", cookies[1].Value.Value);
        Assert.Equal(TimeSpan.Zero, cookies[1].MaxAge);
    }

    [Fact]
    public void UnaSolicitudSinIdentidadNoTieneSesion()
    {
        using var servicios = CrearServicios(new DefaultHttpContext { User = new ClaimsPrincipal() });
        Assert.Null(servicios.GetRequiredService<ISesionActual>().Consultar());
    }

    [Theory]
    [InlineData(null, "Consulta", "2000000000")]
    [InlineData("ana", null, "2000000000")]
    [InlineData("ana", "Consulta", "invalido")]
    [InlineData("ana", "Consulta", "2000000000")]
    public void SoloReconstruyeLaSesionConDatosCompletos(string? nombre, string? rol, string expira)
    {
        var identidad = new ClaimsIdentity();
        if (nombre is not null) identidad.AddClaim(new Claim(ClaimTypes.Name, nombre));
        if (rol is not null) identidad.AddClaim(new Claim("rol", rol));
        identidad.AddClaims([new("exp", expira), new("permiso", "ventas.leer"), new("permiso", "envios.leer")]);
        using var servicios = CrearServicios(new DefaultHttpContext { User = new ClaimsPrincipal(identidad) });

        var sesion = servicios.GetRequiredService<ISesionActual>().Consultar();

        if (nombre is null || rol is null || expira == "invalido")
        {
            Assert.Null(sesion);
            return;
        }

        Assert.NotNull(sesion);
        Assert.Equal("ana", sesion.Usuario);
        Assert.Equal("Consulta", sesion.Rol);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(2000000000).UtcDateTime, sesion.ExpiraEnUtc);
        Assert.Equal(["ventas.leer", "envios.leer"], sesion.Permisos);
    }
}

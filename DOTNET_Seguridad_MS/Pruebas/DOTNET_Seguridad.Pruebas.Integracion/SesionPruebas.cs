using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DOTNET_Seguridad.Api.Seguridad;
using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;
using DOTNET_Seguridad.Persistencia.Contextos;
using DOTNET_Seguridad.Persistencia.Inicializacion;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace DOTNET_Seguridad.Pruebas.Integracion;

public class SesionPruebas(ApiSeguridad api) : IClassFixture<ApiSeguridad>
{
    private const string Ruta = "/api/v1/sesion";

    private HttpClient CrearCliente(string origen = ApiSeguridad.Origen)
    {
        var cliente = api.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(ApiSeguridad.Origen)
        });
        cliente.DefaultRequestHeaders.Add("Origin", origen);
        return cliente;
    }

    [Fact]
    public async Task LaCargaInicialConservaLasDosCuentasYLosHashes()
    {
        await using var alcance = api.Services.CreateAsyncScope();
        var inicio = alcance.ServiceProvider.GetRequiredService<DatosIniciales>();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoEscritura>();

        await inicio.CrearUsuariosAsync();
        var originales = await contexto.Usuarios.AsNoTracking().ToDictionaryAsync(u => u.NombreUsuario);
        await inicio.CrearUsuariosAsync();
        var guardados = await contexto.Usuarios.AsNoTracking().ToListAsync();

        Assert.Equal(2, guardados.Count);
        Assert.Equal(RolUsuario.Operador, originales["ana"].Rol);
        Assert.Equal(RolUsuario.Consulta, originales["luis"].Rol);
        Assert.NotEqual(api.Clave, originales["ana"].HashClave);
        Assert.NotEqual(api.ClaveConsulta, originales["luis"].HashClave);
        foreach (var cuenta in guardados)
        {
            var original = originales[cuenta.NombreUsuario];
            Assert.Equal(original.HashClave, cuenta.HashClave);
            Assert.Equal(original.IdUsuario, cuenta.IdUsuario);
            Assert.Equal(original.Rol, cuenta.Rol);
        }
    }

    [Theory]
    [InlineData("ana", "Operador")]
    [InlineData("luis", "Consulta")]
    public async Task ElNavegadorRecuperaLosPermisosDelTokenYSaleSinRecibirloEnJson(string usuario, string rol)
    {
        await using var alcance = api.Services.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().CrearUsuariosAsync();
        using var cliente = CrearCliente();
        var clave = rol == "Operador" ? api.Clave : api.ClaveConsulta;
        string[] permisos = rol == "Operador"
            ? ["envios.leer", "ventas.leer", "tarifas.leer", "envios.registrar", "tarifas.editar"]
            : ["envios.leer", "ventas.leer", "tarifas.leer"];

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(Ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.DeleteAsync(Ruta)).StatusCode);
        var inicio = await cliente.PostAsJsonAsync(Ruta, new { usuario, clave });
        Assert.Equal(HttpStatusCode.OK, inicio.StatusCode);
        var sesion = await inicio.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, sesion.EnumerateObject().Count());
        Assert.Equal(usuario, sesion.GetProperty("usuario").GetString());
        Assert.Equal(rol, sesion.GetProperty("rol").GetString());
        Assert.Equal(permisos, sesion.GetProperty("permisos").Deserialize<string[]>());
        Assert.True(sesion.GetProperty("expiraEnUtc").GetDateTimeOffset() > DateTimeOffset.UtcNow);

        var cookie = SetCookieHeaderValue.Parse(inicio.Headers.GetValues("Set-Cookie").Single());
        Assert.Equal(SeguridadApi.CookieSesion, cookie.Name.Value);
        Assert.True(cookie.HttpOnly && cookie.Secure);
        Assert.Equal("/", cookie.Path.Value);
        Assert.Null(cookie.Domain.Value);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);

        var token = new JsonWebToken(cookie.Value.Value!);
        Assert.True(Guid.TryParse(token.Subject, out _));
        Assert.Equal(["admision", "seguridad", "tarifas"], token.Audiences.Order());
        Assert.Equal(rol, token.GetPayloadValue<string>("rol"));
        Assert.Equal(permisos, token.GetPayloadValue<string[]>("permiso"));
        var actual = await cliente.GetFromJsonAsync<JsonElement>(Ruta);
        Assert.Equal(sesion.GetRawText(), actual.GetRawText());

        var salida = await cliente.DeleteAsync(Ruta);
        Assert.Equal(HttpStatusCode.NoContent, salida.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(Ruta)).StatusCode);
    }

    [Theory]
    [InlineData("ana")]
    [InlineData("luis")]
    [InlineData("no-existe")]
    public async Task DevuelveElMismoErrorSiFallaLaClaveONoExisteElUsuario(string usuario)
    {
        await using var alcance = api.Services.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().CrearUsuariosAsync();
        using var cliente = CrearCliente();

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { usuario, clave = "otra" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Revisa tu usuario y contraseña.", problema.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task NoAdmiteElRolNiLosPermisosEnLaPeticion()
    {
        await using var alcance = api.Services.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().CrearUsuariosAsync();
        using var cliente = CrearCliente();

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new
        {
            usuario = api.UsuarioConsulta, clave = api.ClaveConsulta,
            rol = "Operador", permisos = new[] { "envios.registrar" }
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task ElPipelineValidaAntesDeProcesarElInicioDeSesion()
    {
        using var cliente = CrearCliente();

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { usuario = " " });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var errores = problema.GetProperty("errors");
        Assert.Equal("Ingresa el usuario.", errores.GetProperty("usuario")[0].GetString());
        Assert.Equal("Ingresa la contraseña.", errores.GetProperty("clave")[0].GetString());
    }

    [Fact]
    public async Task RechazaUnOrigenDistintoAlConfigurado()
    {
        using var cliente = CrearCliente("https://otro.example");

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { usuario = "ana", clave = api.Clave });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
    }

    [Theory]
    [InlineData("sub")]
    [InlineData("sub", "00000000-0000-0000-0000-000000000000")]
    [InlineData("sub", "identificador-invalido")]
    [InlineData("name")]
    [InlineData("rol")]
    public async Task UnaSesionFirmadaConIdentidadIncompletaNoDevuelveDatos(string campo, string? valor = null)
    {
        var datos = new Dictionary<string, object>
        {
            ["sub"] = Guid.NewGuid().ToString(), ["name"] = "ana", ["rol"] = "Operador"
        };
        if (valor is null) datos.Remove(campo);
        else datos[campo] = valor;
        using var cliente = CrearCliente();
        cliente.DefaultRequestHeaders.Add("Cookie", $"{SeguridadApi.CookieSesion}={api.TokenDePrueba(datos)}");

        using var respuesta = await cliente.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
        Assert.DoesNotContain("ana", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnaSolicitudSinJsonDevuelve415YNoAutorizaConsultarNiCerrarSesion()
    {
        using var cliente = CrearCliente();
        using var respuesta = await cliente.PostAsync(Ruta, new StringContent("texto"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Se requiere application/json.", problema.GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync(Ruta)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.DeleteAsync(Ruta)).StatusCode);
    }

    [Fact]
    public async Task UnFalloAlLeerLaCuentaQuedaFueraDeLaRespuesta()
    {
        await using var instancia = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(servicios =>
                servicios.AddScoped<ContextoLectura>(_ => throw new InvalidOperationException("Detalle interno de conexión"))));
        using var cliente = instancia.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(ApiSeguridad.Origen) });
        cliente.DefaultRequestHeaders.Add("Origin", ApiSeguridad.Origen);

        using var respuesta = await cliente.PostAsJsonAsync(Ruta, new { usuario = "ana", clave = api.Clave });

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains("Set-Cookie"));
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("No se pudo completar la operación.", problema.GetProperty("detail").GetString());
        Assert.DoesNotContain("Detalle interno", problema.GetRawText());
    }

    [Fact]
    public async Task LaDocumentacionSoloEstaDisponibleEnDesarrollo()
    {
        using var desarrollo = CrearCliente();
        Assert.Equal(HttpStatusCode.OK, (await desarrollo.GetAsync("/openapi.yaml")).StatusCode);
        await using var produccion = api.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var cliente = produccion.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(ApiSeguridad.Origen) });
        var token = api.TokenDePrueba(new() { ["sub"] = Guid.NewGuid().ToString(), ["name"] = "ana", ["rol"] = "Consulta" });
        cliente.DefaultRequestHeaders.Add("Cookie", $"{SeguridadApi.CookieSesion}={token}");
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/openapi.yaml")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/swagger/index.html")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await cliente.PutAsJsonAsync(Ruta, new { })).StatusCode);
    }
}

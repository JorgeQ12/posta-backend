using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Carter;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Ciudades;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Clientes;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Envios.Comandos;
using DOTNET_Admision_Envios.Api.Endpoints.Admision.Reportes;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Api;

public class EndpointsPruebas : IDisposable
{
    private readonly Mock<ISender> mediador = new(MockBehavior.Strict);
    private readonly ServiceProvider servicios;
    private readonly IEndpointRouteBuilder rutas;
    private readonly Guid operador = Guid.NewGuid();
    private readonly IConfiguration configuracion = new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["OrigenPermitido"] = "https://posta.example" }).Build();
    private static readonly AuthenticationScheme Esquema = new("Bearer", null, typeof(JwtBearerHandler));

    public EndpointsPruebas()
    {
        var coleccion = new ServiceCollection().AddLogging().AddRouting().AddSingleton(mediador.Object);
        ConfiguracionApi.Seguridad(coleccion, configuracion);
        var enlaces = new Mock<LinkGenerator>();
        enlaces.Setup(e => e.GetPathByAddress("ConsultarEnvio",
                It.Is<RouteValueDictionary>(p => (string?)p["numeroGuia"] == "1000001"), default, default, null))
            .Returns("/api/v1/envios/1000001");
        coleccion.AddSingleton(enlaces.Object);
        servicios = coleccion.BuildServiceProvider();
        var mapa = new Mock<IEndpointRouteBuilder>();
        mapa.SetupGet(r => r.ServiceProvider).Returns(servicios);
        mapa.SetupGet(r => r.DataSources).Returns(new List<EndpointDataSource>());
        rutas = mapa.Object;
        ICarterModule[] modulos = [new CiudadEndpoints(), new ClienteEndpoints(), new EnvioEndpoints(), new ReporteEndpoints()];
        foreach (var modulo in modulos) modulo.AddRoutes(rutas);
    }

    [Theory]
    [InlineData("http://posta.example")]
    [InlineData("https://posta.example/otra-ruta")]
    [InlineData(null)]
    public void LaConfiguracionExigeUnOrigenHttpsSinRuta(string? origen)
    {
        configuracion["OrigenPermitido"] = origen;
        Assert.Throws<InvalidOperationException>(() => ConfiguracionApi.Seguridad(new ServiceCollection(), configuracion));
    }

    [Fact]
    public async Task CorsSoloAdmiteElOrigenConfiguradoConCredenciales()
    {
        var politica = await servicios.GetRequiredService<ICorsPolicyProvider>().GetPolicyAsync(new DefaultHttpContext(), null);
        Assert.NotNull(politica);
        Assert.Equal("https://posta.example", Assert.Single(politica.Origins));
        Assert.True(politica.SupportsCredentials);
        Assert.Equal(["GET", "POST"], politica.Methods);
    }

    [Fact]
    public async Task LaSesionSeTomaDeLaCookieYElOperadorDebeTenerUnaIdentidadValida()
    {
        var opciones = OpcionesDeSesion();
        Assert.Equal("admision", opciones.TokenValidationParameters.ValidAudience);
        Assert.True(opciones.TokenValidationParameters.ValidateLifetime);
        var contexto = new DefaultHttpContext { RequestServices = servicios };
        contexto.Request.Headers.Authorization = "Bearer ignorado";
        var sinCookie = new MessageReceivedContext(contexto, Esquema, opciones);
        await opciones.Events.OnMessageReceived(sinCookie);
        Assert.True(sinCookie.Result!.None);
        contexto.Request.Headers.Cookie = "__Host-sesion=sesion-de-prueba";
        var conCookie = new MessageReceivedContext(contexto, Esquema, opciones);
        await opciones.Events.OnMessageReceived(conCookie);
        Assert.Equal("sesion-de-prueba", conCookie.Token);
        foreach (var sujeto in new[] { "invalido", Guid.Empty.ToString() })
        {
            var sesion = await ValidarSujeto(opciones, sujeto);
            Assert.NotNull(sesion.Result!.Failure);
        }
    }

    [Theory]
    [InlineData("ConsultarCiudades", "envios.leer")]
    [InlineData("ConsultarCliente", "envios.registrar")]
    [InlineData("ConsultarEnvio", "envios.leer")]
    [InlineData("RegistrarEnvio", "envios.registrar")]
    [InlineData("ConsultarVentas", "ventas.leer")]
    public async Task CadaRutaExigeSuPermisoAlOperador(string nombre, string permiso)
    {
        var politica = Assert.IsType<string>(Ruta(nombre).Metadata.GetRequiredMetadata<IAuthorizeData>().Policy);
        Assert.Equal(permiso, politica);
        var autorizacion = servicios.GetRequiredService<IAuthorizationService>();
        var autorizado = new ClaimsPrincipal(new ClaimsIdentity([new Claim("permiso", permiso)], "prueba"));
        Assert.True((await autorizacion.AuthorizeAsync(autorizado, null, politica)).Succeeded);
        Assert.False((await autorizacion.AuthorizeAsync(new ClaimsPrincipal(), null, politica)).Succeeded);
    }

    [Fact]
    public async Task ElCatalogoSeDevuelveComoUnaListaConCodigosEnTexto()
    {
        mediador.Setup(m => m.Send(new ConsultarCiudadesConsulta(), default))
            .ReturnsAsync(Resultado<List<ConsultarCiudadesRespuesta>>.Correcto([new("05001", "Medellín")]));
        var respuesta = await Ejecutar("ConsultarCiudades", 200);
        Assert.Equal("05001", respuesta[0].GetProperty("idCiudad").GetString());
    }

    [Theory]
    [InlineData(TipoError.Validacion, 400)]
    [InlineData(TipoError.NoAutorizado, 401)]
    [InlineData(TipoError.Prohibido, 403)]
    [InlineData(TipoError.NoEncontrado, 404)]
    [InlineData(TipoError.Conflicto, 409)]
    [InlineData(TipoError.ReglaDeNegocio, 422)]
    [InlineData(TipoError.NoDisponible, 503)]
    public async Task LaRespuestaDeErrorConservaElEstadoYElDetalle(TipoError tipo, int estado)
    {
        mediador.Setup(m => m.Send(new ConsultarClienteConsulta("CC", "0001"), default))
            .ReturnsAsync(Resultado<ConsultarClienteRespuesta>.Fallo(new(tipo, "Cliente", "Revisa el documento.")));
        var respuesta = await Ejecutar("ConsultarCliente", estado, r =>
            r.QueryString = new("?tipoDocumento=CC&documento=0001"));
        Assert.Equal("Revisa el documento.", respuesta.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task LaGuiaViajaComoTextoSinPerderPrecision()
    {
        const string numero = "9223372036854775807";
        mediador.Setup(m => m.Send(new ConsultarEnvioConsulta(numero), default))
            .ReturnsAsync(Resultado<ConsultarEnvioRespuesta>.Fallo(new(TipoError.NoEncontrado, "Guía", "No existe")));
        await Ejecutar("ConsultarEnvio", 404, r => r.RouteValues["numeroGuia"] = numero);
    }

    [Theory]
    [InlineData("", 1, 20, null)]
    [InlineData("?pagina=2&tamano=10&prefijoGuia=100", 2, 10, "100")]
    public async Task ElReporteAplicaValoresPredeterminadosYAdmiteUnPrefijo(string query, int pagina, int tamano,
        string? prefijo)
    {
        mediador.Setup(m => m.Send(new ConsultarVentasConsulta(pagina, tamano, prefijo), default))
            .ReturnsAsync(Resultado<ConsultarVentasRespuesta>.Correcto(new(pagina, tamano, 0, [])));
        var respuesta = await Ejecutar("ConsultarVentas", 200, r => r.QueryString = new(query));
        Assert.Equal(pagina, respuesta.GetProperty("pagina").GetInt32());
        Assert.Equal(tamano, respuesta.GetProperty("tamano").GetInt32());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ElRegistroUsaElOperadorDeLaSesionYComunicaLaUbicacionOElCampoInvalido(bool valido)
    {
        await ValidarSujeto(OpcionesDeSesion(), operador.ToString());
        var persona = new Persona("CC", "001", "Ana", "Peña", "300", "01", "Calle 10");
        var paquete = new DatosPaquete(2, 1, 1, 1, 1000);
        var solicitud = new RegistrarEnvioSolicitud(persona, persona, paquete, 119);
        var contacto = new PersonaRegistrada("CC", "001", "Ana", null, "Peña", null, "300", "01", "Cali", "Calle 10");
        var resultado = valido
            ? Resultado<RegistrarEnvioRespuesta>.Correcto(new("1000001", DateTimeOffset.UnixEpoch, contacto, contacto,
                paquete, new CobroRespuesta(1, 100, 0, 0, 100, 0.19m, 19, 119)))
            : Resultado<RegistrarEnvioRespuesta>.Invalido(
                new Dictionary<string, string[]> { ["Remitente.IdCiudad"] = ["Ciudad retirada"] });
        mediador.Setup(m => m.Send(new RegistrarEnvioComando(persona, persona, paquete, 119, operador), default))
            .ReturnsAsync(resultado);
        var respuesta = await Ejecutar("RegistrarEnvio", valido ? 201 : 400, r =>
        {
            r.HttpContext.Features.Set(Mock.Of<IHttpRequestBodyDetectionFeature>(f => f.CanHaveBody));
            r.Body = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(solicitud, JsonSerializerOptions.Web));
            r.ContentType = "application/json";
            r.ContentLength = r.Body.Length;
        });
        if (valido) Assert.Equal("1000001", respuesta.GetProperty("numeroGuia").GetString());
        else Assert.Equal("Ciudad retirada", respuesta.GetProperty("errors").GetProperty("remitente.idCiudad")[0].GetString());
    }

    private JwtBearerOptions OpcionesDeSesion()
    {
        // Solo se escribe una clave pública efímera para leer la configuración de los eventos.
        var archivo = Path.GetTempFileName();
        try
        {
            using var clave = RSA.Create(2048);
            File.WriteAllText(archivo, clave.ExportSubjectPublicKeyInfoPem());
            configuracion["Jwt:ClavePublica"] = archivo;
            return servicios.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(Esquema.Name);
        }
        finally
        {
            File.Delete(archivo);
        }
    }

    private async Task<TokenValidatedContext> ValidarSujeto(JwtBearerOptions opciones, string sujeto)
    {
        var contexto = new DefaultHttpContext { RequestServices = servicios };
        var sesion = new TokenValidatedContext(contexto, Esquema, opciones)
        {
            Principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", sujeto)], "prueba"))
        };
        await opciones.Events.OnTokenValidated(sesion);
        return sesion;
    }

    private Endpoint Ruta(string nombre) => rutas.DataSources.SelectMany(s => s.Endpoints)
        .Single(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == nombre);

    private async Task<JsonElement> Ejecutar(string nombre, int estado, Action<HttpRequest>? preparar = null)
    {
        var ruta = Ruta(nombre);
        var contexto = new DefaultHttpContext { RequestServices = servicios };
        contexto.Request.Method = Assert.Single(ruta.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods);
        preparar?.Invoke(contexto.Request);
        using var cuerpo = new MemoryStream();
        contexto.Response.Body = cuerpo;
        await ruta.RequestDelegate!(contexto);
        Assert.Equal(estado, contexto.Response.StatusCode);
        if (estado == 201) Assert.Equal("/api/v1/envios/1000001", contexto.Response.Headers.Location.ToString());
        return JsonSerializer.Deserialize<JsonElement>(cuerpo.ToArray());
    }

    public void Dispose() => servicios.Dispose();
}

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using DOTNET_Admision_Envios.Persistencia.Inicializacion;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class ServidorAdmision : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Origen = "https://admision.test";
    public static readonly Guid Operador = Guid.NewGuid();
    public HttpStatusCode EstadoTarifas { get; set; } = HttpStatusCode.OK;
    private readonly SqliteConnection conexion = new("Data Source=:memory:");
    private readonly RSA rsa = RSA.Create(2048);
    private readonly string clavePublica = Path.Combine(AppContext.BaseDirectory, $"admision-{Guid.NewGuid():N}.pub");

    public ServidorAdmision()
    {
        File.WriteAllText(clavePublica, rsa.ExportSubjectPublicKeyInfoPem());
        ClientOptions.BaseAddress = new Uri(Origen);
    }

    public async Task InitializeAsync()
    {
        await conexion.OpenAsync();
        await using var alcance = Services.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<ContextoEscritura>().Database.EnsureCreatedAsync();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().InsertarFaltantesAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    public HttpClient ConSesion(string rol, string[] permisos, string? sujeto = null, DateTime? vencimientoUtc = null)
    {
        var atributos = new List<Claim> { new("sub", sujeto ?? Operador.ToString()), new("rol", rol) };
        atributos.AddRange(permisos.Select(p => new Claim("permiso", p)));
        var token = new JwtSecurityToken("DOTNET_Seguridad_MS", "admision", atributos,
            expires: vencimientoUtc ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256));

        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Add("Cookie", $"__Host-sesion={new JwtSecurityTokenHandler().WriteToken(token)}");
        return cliente;
    }

    public static Dictionary<string, object> SolicitudValida() => new()
    {
        ["remitente"] = new { tipoDocumento = "CC", documento = "123", primerNombre = "Ana", primerApellido = "Díaz",
            telefono = "3000000001", idCiudad = "11001", direccion = "Calle 10 # 15-20" },
        ["destinatario"] = new { tipoDocumento = "CC", documento = "456", primerNombre = "Luis", primerApellido = "Vega",
            telefono = "3000000002", idCiudad = "05001", direccion = "Carrera 15 # 8-30" },
        ["paquete"] = new { peso = 4, largo = 0.4, ancho = 0.3, alto = 0.2, valorDeclarado = 80000 },
        ["totalAceptado"] = 54085.50m
    };

    protected override void ConfigureWebHost(IWebHostBuilder host)
    {
        host.UseSetting("ArchivoPrivado", string.Empty)
            .UseSetting("BaseDatos:Inicializar", "false")
            .UseSetting("ConnectionStrings:Lectura", "Host=lectura.test")
            .UseSetting("ConnectionStrings:Escritura", "Host=escritura.test")
            .UseSetting("Tarifas:Url", "https://tarifas.test")
            .UseSetting("OrigenPermitido", Origen)
            .UseSetting("Jwt:ClavePublica", clavePublica);

        // Ambos contextos comparten una base efímera. Solo se sustituye la conexión externa con Tarifas.
        host.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoEscritura>>();
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoLectura>>();
            servicios.AddDbContext<ContextoEscritura>(opciones => opciones.UseSqlite(conexion));
            servicios.AddDbContext<ContextoLectura>(opciones => opciones.UseSqlite(conexion));
            servicios.AddHttpClient(nameof(IServicioTarifas))
                .ConfigurePrimaryHttpMessageHandler(() => new TransporteTarifas(this));
        });
    }

    private sealed class TransporteTarifas(ServidorAdmision servidor) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken ct)
        {
            Assert.Equal("Bearer", solicitud.Headers.Authorization?.Scheme);
            Assert.False(solicitud.Headers.Contains("Cookie"));
            var estado = servidor.EstadoTarifas;
            return Task.FromResult(new HttpResponseMessage(estado)
            {
                Content = estado == HttpStatusCode.OK
                    ? JsonContent.Create(new
                    {
                        idTarifa = 1, precioBase = 45000, kilosBase = 5, precioKiloExtra = 2000,
                        volumen = 0.024m, flete = 45000, tasaRecargo = 0.01m, recargo = 450, subtotal = 45450,
                        porcentajeIva = 0.19m, iva = 8635.50m, total = 54085.50m
                    })
                    : JsonContent.Create(new
                    {
                        detail = estado == HttpStatusCode.BadRequest
                            ? "Revisa el peso y las medidas del paquete."
                            : "El paquete supera el valor declarado permitido."
                    })
            });
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            conexion.Dispose();
            rsa.Dispose();
            File.Delete(clavePublica);
        }
    }
}

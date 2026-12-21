using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using DOTNET_Tarifas_Envios.Persistencia.Contextos;
using DOTNET_Tarifas_Envios.Persistencia.Inicializacion;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Integracion;

public sealed class ServidorTarifas : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Origen = "https://localhost:7443";
    public string Token { get; }
    public string TokenConsulta { get; }
    public string TokenSinLecturaTarifas { get; }
    public string TokenSinIdentificador { get; }
    public string TokenIdentificadorVacio { get; }
    private readonly string clavePublica = Path.GetTempFileName();
    private readonly InMemoryDatabaseRoot datos = new();

    public ServidorTarifas()
    {
        ClientOptions.BaseAddress = new Uri(Origen);
        using var rsa = RSA.Create(2048);
        File.WriteAllText(clavePublica, rsa.ExportSubjectPublicKeyInfoPem());
        var credenciales = new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256);
        Token = Emitir(Guid.NewGuid(), "Operador", "envios.leer", "ventas.leer", "tarifas.leer", "envios.registrar", "tarifas.editar");
        TokenConsulta = Emitir(Guid.NewGuid(), "Consulta", "envios.leer", "ventas.leer", "tarifas.leer");
        TokenSinLecturaTarifas = Emitir(Guid.NewGuid(), "Operador", "envios.leer", "ventas.leer", "envios.registrar");
        TokenSinIdentificador = Emitir(null, "Consulta", "tarifas.leer");
        TokenIdentificadorVacio = Emitir(Guid.Empty, "Consulta", "tarifas.leer");

        string Emitir(Guid? identificador, string rol, params string[] permisos)
        {
            var datos = permisos.Select(permiso => new Claim("permiso", permiso)).ToList();
            datos.Add(new Claim("rol", rol));
            if (identificador.HasValue) datos.Add(new Claim("sub", identificador.Value.ToString()));
            var token = new JwtSecurityToken(
                issuer: "DOTNET_Seguridad_MS", audience: "tarifas",
                claims: datos,
                expires: DateTime.UtcNow.AddMinutes(10), signingCredentials: credenciales);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public async Task InitializeAsync()
    {
        await using var alcance = Services.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<DatosIniciales>().CargarAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ArchivoPrivado", string.Empty)
            .UseSetting("Jwt:ClavePublica", clavePublica)
            .UseSetting("OrigenPermitido", Origen)
            .UseSetting("ConnectionStrings:Escritura", "Host=escritura")
            .UseSetting("ConnectionStrings:Lectura", "Host=lectura")
            .UseSetting("BaseDatos:Inicializar", "false");
        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoEscritura>>();
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoLectura>>();
            servicios.AddDbContext<ContextoEscritura>(opciones => opciones.UseInMemoryDatabase("tarifas", datos));
            servicios.AddDbContext<ContextoLectura>(opciones => opciones.UseInMemoryDatabase("tarifas", datos));
        });
    }

    public HttpClient CrearNavegador(string? token = null)
    {
        var cliente = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(Origen) });
        cliente.DefaultRequestHeaders.Add("Cookie", $"__Host-sesion={token ?? Token}");
        return cliente;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            File.Delete(clavePublica);
    }
}

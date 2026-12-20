using System.Security.Cryptography;
using DOTNET_Seguridad.Persistencia.Contextos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DOTNET_Seguridad.Pruebas.Integracion;

public sealed class ApiSeguridad : WebApplicationFactory<Program>
{
    public const string Origen = "https://localhost:7443";
    public string Clave { get; } = Guid.NewGuid().ToString();
    public string UsuarioConsulta { get; init; } = "luis";
    public string ClaveConsulta { get; init; } = Guid.NewGuid().ToString();
    private readonly string _id = Guid.NewGuid().ToString("N");
    private readonly string _privada = Path.GetTempFileName();
    private readonly string _publica = Path.GetTempFileName();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        using var rsa = RSA.Create(2048);
        File.WriteAllText(_privada, rsa.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(_publica, rsa.ExportSubjectPublicKeyInfoPem());

        builder.UseSetting("ArchivoPrivado", string.Empty)
            .UseSetting("BaseDatos:Inicializar", "false")
            .UseSetting("ConnectionStrings:Lectura", "Host=lectura")
            .UseSetting("ConnectionStrings:Escritura", "Host=escritura")
            .UseSetting("Jwt:ClavePrivada", _privada)
            .UseSetting("Jwt:ClavePublica", _publica)
            .UseSetting("Operador:Usuario", "ana")
            .UseSetting("Operador:Clave", Clave)
            .UseSetting("Consulta:Usuario", UsuarioConsulta)
            .UseSetting("Consulta:Clave", ClaveConsulta)
            .UseSetting("OrigenPermitido", Origen);

        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoEscritura>>();
            servicios.RemoveAll<IDbContextOptionsConfiguration<ContextoLectura>>();
            servicios.AddDbContext<ContextoEscritura>(x => x.UseInMemoryDatabase(_id));
            servicios.AddDbContext<ContextoLectura>(x => x.UseInMemoryDatabase(_id));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            File.Delete(_privada);
            File.Delete(_publica);
        }
    }
}

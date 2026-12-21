using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Api;

public sealed class ServidorAdmision : WebApplicationFactory<Program>
{
    public const string Origen = "https://admision.test";
    public static readonly Guid Operador = Guid.NewGuid();
    private readonly RSA rsa = RSA.Create(2048);
    private readonly string clavePublica = Path.Combine(AppContext.BaseDirectory, $"admision-{Guid.NewGuid():N}.pub");

    public ServidorAdmision()
    {
        File.WriteAllText(clavePublica, rsa.ExportSubjectPublicKeyInfoPem());
        ClientOptions.BaseAddress = new Uri(Origen);
    }

    public HttpClient ConSesion(string rol, string[] permisos, string? sujeto = null)
    {
        var atributos = new List<Claim> { new("sub", sujeto ?? Operador.ToString()), new("rol", rol) };
        atributos.AddRange(permisos.Select(p => new Claim("permiso", p)));
        var token = new JwtSecurityToken("DOTNET_Seguridad_MS", "admision", atributos,
            expires: DateTime.UtcNow.AddMinutes(5),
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

        // Se ejercitan la autenticación, las políticas, Carter y la validación de MediatR sin abrir conexiones.
        host.ConfigureTestServices(servicios =>
        {
            var remitente = new PersonaRegistrada("CC", "123", "Ana", null, "Díaz", null, "3000000001", "11001", "Bogotá", "Calle 10");
            var destino = new PersonaRegistrada("CC", "456", "Luis", null, "Vega", null, "3000000002", "05001", "Medellín", "Carrera 15");
            var cobro = new CobroRespuesta(0.024m, 45000, 0.01m, 450, 45450, 0.19m, 8635.50m, 54085.50m);
            var fecha = DateTimeOffset.UtcNow;

            Simular<ConsultarCiudadesConsulta, List<ConsultarCiudadesRespuesta>>(servicios, _ => [new("11001", "Bogotá")]);
            Simular<ConsultarVentasConsulta, ConsultarVentasRespuesta>(servicios, c => new(c.Pagina, c.Tamano, 0, []));
            Simular<ConsultarEnvioConsulta, ConsultarEnvioRespuesta>(servicios,
                c => new(c.NumeroGuia, fecha, remitente, destino, new DatosPaquete(4, 0.4m, 0.3m, 0.2m, 80000), cobro));
            Simular<RegistrarEnvioComando, RegistrarEnvioRespuesta>(servicios, c =>
            {
                Assert.Equal(Operador, c.IdUsuario);
                return new("1000001", fecha, remitente, destino, c.Paquete, cobro);
            });
        });
    }

    private static void Simular<T, TRespuesta>(IServiceCollection servicios, Func<T, TRespuesta> responder)
        where T : IRequest<Resultado<TRespuesta>> =>
        servicios.AddSingleton<IRequestHandler<T, Resultado<TRespuesta>>>(new Manejador<T, TRespuesta>(responder));

    private sealed class Manejador<T, TRespuesta>(Func<T, TRespuesta> responder)
        : IRequestHandler<T, Resultado<TRespuesta>> where T : IRequest<Resultado<TRespuesta>>
    {
        public Task<Resultado<TRespuesta>> Handle(T solicitud, CancellationToken ct) =>
            Task.FromResult(Resultado<TRespuesta>.Correcto(responder(solicitud)));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            rsa.Dispose();
            File.Delete(clavePublica);
        }
    }
}

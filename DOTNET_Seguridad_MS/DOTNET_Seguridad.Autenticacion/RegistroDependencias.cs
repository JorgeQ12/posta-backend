using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Autenticacion.Claves;
using DOTNET_Seguridad.Autenticacion.Opciones;
using DOTNET_Seguridad.Autenticacion.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Seguridad.Autenticacion;

public static class RegistroDependencias
{
    public static IServiceCollection AgregarAutenticacion(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var opciones = configuracion.GetSection("Jwt").Get<OpcionesJwt>();
        if (opciones is null || !File.Exists(opciones.ClavePrivada) || !File.Exists(opciones.ClavePublica))
            throw new InvalidOperationException("Configura Jwt:ClavePrivada y Jwt:ClavePublica con rutas a archivos PEM existentes.");
        if (string.IsNullOrWhiteSpace(opciones.Emisor) || opciones.DuracionMinutos < 1)
            throw new InvalidOperationException("Configura Jwt:Emisor y una duración positiva en Jwt:DuracionMinutos.");

        servicios.AddSingleton(opciones);
        servicios.AddSingleton<IPasswordHasher<string>, PasswordHasher<string>>();
        servicios.AddSingleton<IServicioClaves, ServicioClaves>();
        servicios.AddSingleton<IEmisorToken, EmisorToken>();
        return servicios;
    }
}

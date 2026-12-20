using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using DOTNET_Admision_Envios.Integracion.Http;
using DOTNET_Admision_Envios.Integracion.Tarifas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DOTNET_Admision_Envios.Integracion;

public static class RegistroDependencias
{
    public static void AgregarIntegracion(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddOptions<OpcionesTarifas>().Bind(configuracion.GetSection("Tarifas"))
            .Validate(o => o.Url is { IsAbsoluteUri: true, Scheme: "https" }, "Configura Tarifas:Url con una dirección HTTPS.")
            .Validate(o => o.TiempoEspera > TimeSpan.Zero && o.ConexionesMaximas > 0, "Revisa los límites de conexión de Tarifas.")
            .ValidateOnStart();

        servicios.AddHttpContextAccessor();
        servicios.AddTransient<ManejadorTokenOperador>();
        servicios.AddHttpClient<IServicioTarifas, ClienteTarifas>((proveedor, cliente) =>
        {
            var opciones = proveedor.GetRequiredService<IOptions<OpcionesTarifas>>().Value;
            cliente.BaseAddress = opciones.Url;
            cliente.Timeout = opciones.TiempoEspera;
        })
        .ConfigurePrimaryHttpMessageHandler(proveedor => new HttpClientHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,
            MaxConnectionsPerServer = proveedor.GetRequiredService<IOptions<OpcionesTarifas>>().Value.ConexionesMaximas
        })
        .AddHttpMessageHandler<ManejadorTokenOperador>();
    }
}

using Microsoft.Extensions.Configuration;

namespace DOTNET_Seguridad.Persistencia.Opciones;

internal sealed class OpcionesConexion
{
    public string Lectura { get; init; } = string.Empty;
    public string Escritura { get; init; } = string.Empty;

    internal static OpcionesConexion Leer(IConfiguration configuracion)
    {
        var conexiones = configuracion.GetSection("ConnectionStrings").Get<OpcionesConexion>() ?? new();
        if (string.IsNullOrWhiteSpace(conexiones.Lectura))
            throw new InvalidOperationException("Configura ConnectionStrings:Lectura.");
        if (string.IsNullOrWhiteSpace(conexiones.Escritura))
            throw new InvalidOperationException("Configura ConnectionStrings:Escritura.");

        return conexiones;
    }
}

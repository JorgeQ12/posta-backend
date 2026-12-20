using Microsoft.Extensions.Configuration;

namespace DOTNET_Tarifas_Envios.Persistencia.Opciones;

internal sealed class OpcionesConexion
{
    public required string Lectura { get; init; }
    public required string Escritura { get; init; }

    internal static OpcionesConexion Leer(IConfiguration configuracion)
    {
        var escritura = configuracion.GetConnectionString("Escritura");
        var lectura = configuracion.GetConnectionString("Lectura");
        if (string.IsNullOrWhiteSpace(escritura))
            throw new InvalidOperationException("Falta configurar ConnectionStrings:Escritura.");
        if (string.IsNullOrWhiteSpace(lectura))
            throw new InvalidOperationException("Falta configurar ConnectionStrings:Lectura.");

        return new OpcionesConexion { Lectura = lectura, Escritura = escritura };
    }
}

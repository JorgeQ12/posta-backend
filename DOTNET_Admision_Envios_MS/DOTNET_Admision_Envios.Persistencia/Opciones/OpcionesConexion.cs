using Microsoft.Extensions.Configuration;

namespace DOTNET_Admision_Envios.Persistencia.Opciones;

internal sealed class OpcionesConexion
{
    public required string Lectura { get; init; }
    public required string Escritura { get; init; }

    internal static OpcionesConexion Leer(IConfiguration configuracion)
    {
        var lectura = configuracion.GetConnectionString("Lectura");
        var escritura = configuracion.GetConnectionString("Escritura");
        if (string.IsNullOrWhiteSpace(lectura))
            throw new InvalidOperationException("Falta configurar ConnectionStrings:Lectura.");
        if (string.IsNullOrWhiteSpace(escritura))
            throw new InvalidOperationException("Falta configurar ConnectionStrings:Escritura.");

        return new OpcionesConexion { Lectura = lectura, Escritura = escritura };
    }
}

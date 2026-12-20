namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

public sealed record Ciudad(string IdCiudad, string Nombre)
{
    public DateTimeOffset FechaCreacion { get; private set; }
    public DateTimeOffset? FechaActualizacion { get; private set; }
}

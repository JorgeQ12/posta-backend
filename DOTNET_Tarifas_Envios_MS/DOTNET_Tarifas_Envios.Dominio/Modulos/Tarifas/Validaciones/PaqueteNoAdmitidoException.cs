namespace DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Validaciones;

public sealed class PaqueteNoAdmitidoException(string titulo, string detalle) : Exception(detalle)
{
    public string Titulo { get; } = titulo;
}

namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

public sealed class Cliente
{
    public long IdCliente { get; private set; }
    public string TipoDocumento { get; private init; }
    public string Documento { get; private init; }
    public DateTimeOffset FechaCreacion { get; private set; }

    public Cliente(string tipoDocumento, string documento)
    {
        if (!DocumentoValido(tipoDocumento, documento))
            throw new ArgumentException("El documento no corresponde al tipo seleccionado.", nameof(documento));
        TipoDocumento = tipoDocumento;
        Documento = documento.ToUpperInvariant();
    }

    public static bool DocumentoValido(string? tipo, string? numero) =>
        !string.IsNullOrEmpty(numero) && tipo switch
        {
            "CC" or "NIT" => numero.All(char.IsAsciiDigit),
            "CE" or "Pasaporte" => numero.All(char.IsAsciiLetterOrDigit),
            _ => false
        };
}

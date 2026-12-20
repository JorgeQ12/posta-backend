namespace DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;

public sealed record Error(
    TipoError Tipo,
    string Titulo,
    string Detalle,
    IDictionary<string, string[]>? Campos = null,
    IDictionary<string, object?>? Datos = null);

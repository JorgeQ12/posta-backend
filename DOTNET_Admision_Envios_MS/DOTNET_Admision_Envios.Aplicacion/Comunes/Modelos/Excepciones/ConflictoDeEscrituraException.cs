namespace DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos.Excepciones;

public sealed class ConflictoDeEscrituraException(Exception causa)
    : Exception("Otra operación modificó los datos durante el registro.", causa);

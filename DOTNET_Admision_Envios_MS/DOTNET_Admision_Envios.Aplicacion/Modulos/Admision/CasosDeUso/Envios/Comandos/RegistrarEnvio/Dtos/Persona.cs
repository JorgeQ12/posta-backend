namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;

public sealed record Persona(string TipoDocumento, string Documento, string PrimerNombre, string PrimerApellido,
    string Telefono, string IdCiudad, string Direccion, string? SegundoNombre = null, string? SegundoApellido = null);

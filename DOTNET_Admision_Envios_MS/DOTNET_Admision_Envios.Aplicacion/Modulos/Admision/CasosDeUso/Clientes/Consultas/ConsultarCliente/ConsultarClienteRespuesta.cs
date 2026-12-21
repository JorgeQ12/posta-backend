namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;

public sealed record ConsultarClienteRespuesta(
    string TipoDocumento, string Documento, string PrimerNombre, string? SegundoNombre,
    string PrimerApellido, string? SegundoApellido, string Telefono, string IdCiudad, string NombreCiudad, string Direccion);

using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

public sealed record PersonaRegistrada(string TipoDocumento, string Documento, string PrimerNombre, string? SegundoNombre,
    string PrimerApellido, string? SegundoApellido, string Telefono, string IdCiudad, string NombreCiudad, string Direccion)
{
    public static PersonaRegistrada Desde(HistorialCliente h) =>
        new(h.Cliente.TipoDocumento, h.Cliente.Documento, h.PrimerNombre, h.SegundoNombre, h.PrimerApellido,
            h.SegundoApellido, h.Telefono, h.IdCiudad, h.NombreCiudad, h.Direccion);
}

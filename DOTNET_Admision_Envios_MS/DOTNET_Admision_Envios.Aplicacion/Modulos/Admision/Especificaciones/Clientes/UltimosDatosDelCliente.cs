using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Clientes;

public sealed class UltimosDatosDelCliente : Specification<Envio, ConsultarClienteRespuesta>
{
    public UltimosDatosDelCliente(string tipo, string documento)
    {
        var numero = documento.ToUpperInvariant();
        Query.Where(e =>
            (e.Remitente.Cliente.TipoDocumento == tipo && e.Remitente.Cliente.Documento == numero) ||
            (e.Destinatario.Cliente.TipoDocumento == tipo && e.Destinatario.Cliente.Documento == numero));

        // La última guía determina la dirección vigente aunque reutilice un historial anterior.
        // Si el cliente aparece en ambos extremos de la guía, prevalecen los datos del remitente.
        Query.OrderByDescending(e => e.NumeroGuia.Length).ThenByDescending(e => e.NumeroGuia);
        Query.Select(e => e.Remitente.Cliente.TipoDocumento == tipo && e.Remitente.Cliente.Documento == numero
            ? new ConsultarClienteRespuesta(tipo, numero, e.Remitente.PrimerNombre, e.Remitente.SegundoNombre,
                e.Remitente.PrimerApellido, e.Remitente.SegundoApellido, e.Remitente.Telefono,
                e.Remitente.IdCiudad, e.Remitente.NombreCiudad, e.Remitente.Direccion)
            : new ConsultarClienteRespuesta(tipo, numero, e.Destinatario.PrimerNombre, e.Destinatario.SegundoNombre,
                e.Destinatario.PrimerApellido, e.Destinatario.SegundoApellido, e.Destinatario.Telefono,
                e.Destinatario.IdCiudad, e.Destinatario.NombreCiudad, e.Destinatario.Direccion));
    }
}

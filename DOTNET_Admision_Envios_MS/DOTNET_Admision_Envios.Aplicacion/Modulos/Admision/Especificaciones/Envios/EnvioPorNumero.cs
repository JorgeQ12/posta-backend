using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;

public sealed class EnvioPorNumero : SingleResultSpecification<Envio, ConsultarEnvioRespuesta>
{
    public EnvioPorNumero(NumeroGuia numero)
    {
        Query.Where(e => e.NumeroGuia == numero);
        Query.Select(e => new ConsultarEnvioRespuesta(e.NumeroGuia.Valor, e.FechaCreacion,
            new PersonaRegistrada(e.Remitente.Cliente.TipoDocumento, e.Remitente.Cliente.Documento,
                e.Remitente.PrimerNombre, e.Remitente.SegundoNombre, e.Remitente.PrimerApellido, e.Remitente.SegundoApellido,
                e.Remitente.Telefono, e.Remitente.IdCiudad, e.Remitente.NombreCiudad, e.Remitente.Direccion),
            new PersonaRegistrada(e.Destinatario.Cliente.TipoDocumento, e.Destinatario.Cliente.Documento,
                e.Destinatario.PrimerNombre, e.Destinatario.SegundoNombre, e.Destinatario.PrimerApellido, e.Destinatario.SegundoApellido,
                e.Destinatario.Telefono, e.Destinatario.IdCiudad, e.Destinatario.NombreCiudad, e.Destinatario.Direccion),
            new DatosPaquete(e.Paquete.Peso, e.Paquete.Largo, e.Paquete.Ancho, e.Paquete.Alto, e.Paquete.ValorDeclarado),
            new CobroRespuesta(e.Paquete.Largo * e.Paquete.Ancho * e.Paquete.Alto, e.Cobro.Flete, e.Cobro.TasaRecargo, e.Cobro.Recargo,
                e.Cobro.Subtotal, e.Cobro.PorcentajeIva, e.Cobro.Iva, e.Cobro.Total)));
    }
}

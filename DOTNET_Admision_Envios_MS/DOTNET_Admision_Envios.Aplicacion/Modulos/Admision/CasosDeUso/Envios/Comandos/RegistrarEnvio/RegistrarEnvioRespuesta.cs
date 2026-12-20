using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;

public sealed record RegistrarEnvioRespuesta(long NumeroGuia, DateTimeOffset FechaCreacion, PersonaRegistrada Remitente,
    PersonaRegistrada Destinatario, DatosPaquete Paquete, CobroRespuesta Cobro)
{
    public static RegistrarEnvioRespuesta Desde(Envio envio)
    {
        var p = envio.Paquete;
        var c = envio.Cobro;
        return new RegistrarEnvioRespuesta(envio.NumeroGuia.Valor, envio.FechaCreacion,
            PersonaRegistrada.Desde(envio.Remitente), PersonaRegistrada.Desde(envio.Destinatario),
            new DatosPaquete(p.Peso, p.Largo, p.Ancho, p.Alto, p.ValorDeclarado),
            new CobroRespuesta(p.Volumen, c.Flete, c.TasaRecargo, c.Recargo, c.Subtotal, c.PorcentajeIva, c.Iva, c.Total));
    }
}

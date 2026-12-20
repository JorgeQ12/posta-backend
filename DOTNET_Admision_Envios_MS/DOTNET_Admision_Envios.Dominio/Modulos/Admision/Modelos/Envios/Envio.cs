using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

public sealed class Envio
{
    public NumeroGuia NumeroGuia { get; private init; }
    public DateTimeOffset FechaCreacion { get; private set; }
    public Guid IdUsuario { get; private init; }
    public long IdRemitente { get; private init; }
    public long IdDestinatario { get; private init; }
    public HistorialCliente Remitente { get; private init; } = null!;
    public HistorialCliente Destinatario { get; private init; } = null!;
    public Paquete Paquete { get; private init; } = null!;
    public DetalleCobro Cobro { get; private init; } = null!;

    private Envio() { }

    public static Envio Registrar(NumeroGuia numero, Guid operador, HistorialCliente remitente,
        HistorialCliente destinatario, Paquete paquete, DetalleCobro cobro)
    {
        if (operador == Guid.Empty) throw new ArgumentException("Falta el operador.", nameof(operador));
        ArgumentOutOfRangeException.ThrowIfLessThan(numero.Valor, NumeroGuia.Inicial);
        ArgumentNullException.ThrowIfNull(paquete);
        ArgumentNullException.ThrowIfNull(cobro);
        ArgumentNullException.ThrowIfNull(remitente);
        ArgumentNullException.ThrowIfNull(destinatario);

        return new Envio
        {
            NumeroGuia = numero, IdUsuario = operador,
            Remitente = remitente, Destinatario = destinatario,
            IdRemitente = remitente.IdHistorial, IdDestinatario = destinatario.IdHistorial,
            Paquete = paquete, Cobro = cobro
        };
    }
}

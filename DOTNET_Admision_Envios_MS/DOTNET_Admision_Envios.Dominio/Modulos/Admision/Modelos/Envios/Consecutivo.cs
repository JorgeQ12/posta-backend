using System.Globalization;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

public sealed class Consecutivo
{
    public const string TipoGuia = "GUIA";

    public int IdConsecutivo { get; private set; }
    public string TipoDocumento { get; private set; } = null!;
    public long NumeroInicial { get; private set; }
    public long UltimoNumero { get; private set; }
    public DateTimeOffset FechaCreacion { get; private set; }
    public DateTimeOffset? FechaActualizacion { get; private set; }

    private Consecutivo() { }

    public static Consecutivo ParaGuias() => new()
    {
        TipoDocumento = TipoGuia,
        NumeroInicial = NumeroGuia.ConsecutivoInicial,
        UltimoNumero = NumeroGuia.ConsecutivoInicial - 1
    };

    public NumeroGuia SiguienteGuia()
    {
        if (TipoDocumento != TipoGuia)
            throw new InvalidOperationException("El consecutivo no corresponde a una guía.");

        var siguiente = checked(UltimoNumero + 1);
        var guia = new NumeroGuia(siguiente.ToString(CultureInfo.InvariantCulture));
        UltimoNumero = siguiente;
        return guia;
    }
}

using System.Globalization;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.ObjetosDeValor.Envios;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Validaciones;

namespace DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

public sealed class Tarifa
{
    private readonly List<Recargo> _recargos = [];

    public int IdTarifa { get; private set; }
    public decimal PrecioBase { get; private set; }
    public decimal KilosBase { get; private set; }
    public decimal PrecioKiloExtra { get; private set; }
    public decimal VolumenMaximo { get; private set; }
    public decimal ValorMaximo { get; private set; }
    public decimal PorcentajeIva { get; private set; }
    public DateTimeOffset FechaCreacion { get; private set; }
    public DateTimeOffset? FechaActualizacion { get; private set; }
    public IReadOnlyCollection<Recargo> Recargos => _recargos.AsReadOnly();

    private Tarifa() { }

    public Tarifa(int idTarifa, decimal precioBase, decimal kilosBase, decimal precioKiloExtra,
        decimal volumenMaximo, decimal valorMaximo, decimal porcentajeIva, IEnumerable<Recargo>? recargos = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idTarifa);
        ArgumentOutOfRangeException.ThrowIfNegative(precioBase);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kilosBase);
        ArgumentOutOfRangeException.ThrowIfNegative(precioKiloExtra);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(volumenMaximo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(valorMaximo);
        ArgumentOutOfRangeException.ThrowIfNegative(porcentajeIva);

        IdTarifa = idTarifa;
        PrecioBase = precioBase;
        KilosBase = kilosBase;
        PrecioKiloExtra = precioKiloExtra;
        VolumenMaximo = volumenMaximo;
        ValorMaximo = valorMaximo;
        PorcentajeIva = porcentajeIva;
        if (recargos is not null)
        {
            _recargos.AddRange(recargos);
            ValidarRangos();
        }
    }

    public Cotizacion Cotizar(DatosPaquete paquete)
    {
        ArgumentNullException.ThrowIfNull(paquete);
        ValidarAdmision(paquete);

        var kilosExtra = Math.Max(0m, paquete.Peso - KilosBase);
        var flete = Redondear(PrecioBase + kilosExtra * PrecioKiloExtra);
        var tasa = ObtenerTasaRecargo(paquete.ValorDeclarado);
        var recargo = Redondear(flete * tasa);
        var iva = Redondear((flete + recargo) * PorcentajeIva);

        return new Cotizacion(this, paquete.Volumen, flete, tasa, recargo, iva);
    }

    private void ValidarAdmision(DatosPaquete paquete)
    {
        if (paquete.ValorDeclarado > ValorMaximo)
            throw new PaqueteNoAdmitidoException("Valor declarado excedido",
                $"El valor declarado supera el máximo permitido de ${Formato(ValorMaximo)}.");

        if (paquete.Volumen > VolumenMaximo)
            throw new PaqueteNoAdmitidoException("Volumen excedido",
                $"El volumen supera el máximo permitido de {Formato(VolumenMaximo)} m³.");
    }

    private void ValidarRangos()
    {
        var anterior = 0m;
        foreach (var rango in _recargos.OrderBy(r => r.Desde))
        {
            if (rango.IdTarifa != IdTarifa || rango.Desde != anterior)
                throw new InvalidOperationException("Los recargos deben cubrir la tarifa sin vacíos ni cruces.");
            anterior = rango.Hasta;
        }

        if (anterior < ValorMaximo)
            throw new InvalidOperationException("Los recargos no cubren todo el valor declarado permitido.");
    }

    private decimal ObtenerTasaRecargo(decimal valorDeclarado) =>
        _recargos.Single(r => r.Contiene(valorDeclarado)).Tasa;

    private static decimal Redondear(decimal valor) =>
        decimal.Round(valor, 2, MidpointRounding.AwayFromZero);

    private static string Formato(decimal valor) =>
        valor.ToString("#,0.############################", CultureInfo.GetCultureInfo("es-CO"));
}

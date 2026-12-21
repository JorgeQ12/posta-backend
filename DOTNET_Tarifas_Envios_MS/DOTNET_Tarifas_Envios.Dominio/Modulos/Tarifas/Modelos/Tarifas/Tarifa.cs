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
        : this(precioBase, kilosBase, precioKiloExtra, volumenMaximo, valorMaximo, porcentajeIva)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idTarifa);
        IdTarifa = idTarifa;
        if (recargos is not null)
        {
            _recargos.AddRange(recargos);
            ValidarRangos();
        }
    }

    private Tarifa(decimal precioBase, decimal kilosBase, decimal precioKiloExtra,
        decimal volumenMaximo, decimal valorMaximo, decimal porcentajeIva)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(precioBase);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kilosBase);
        ArgumentOutOfRangeException.ThrowIfNegative(precioKiloExtra);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(volumenMaximo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(valorMaximo);
        ArgumentOutOfRangeException.ThrowIfNegative(porcentajeIva);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(porcentajeIva, 1m);

        PrecioBase = precioBase;
        KilosBase = kilosBase;
        PrecioKiloExtra = precioKiloExtra;
        VolumenMaximo = volumenMaximo;
        ValorMaximo = valorMaximo;
        PorcentajeIva = porcentajeIva;
    }

    public static Tarifa CrearVersion(decimal precioBase, decimal kilosBase, decimal precioKiloExtra,
        decimal volumenMaximo, decimal valorMaximo, decimal porcentajeIva,
        IEnumerable<(decimal Desde, decimal Hasta, decimal Tasa)> recargos)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(precioBase);
        var tarifa = new Tarifa(precioBase, kilosBase, precioKiloExtra, volumenMaximo, valorMaximo, porcentajeIva);
        tarifa._recargos.AddRange(recargos.Select(r => new Recargo(r.Desde, r.Hasta, r.Tasa)));
        tarifa.ValidarRangos();
        return tarifa;
    }

    /// <summary>Calcula el flete por peso, suma el recargo por valor declarado y aplica el IVA al subtotal.</summary>
    public Cotizacion Cotizar(DatosPaquete paquete)
    {
        ArgumentNullException.ThrowIfNull(paquete);
        var volumen = ValidarYCalcularVolumen(paquete);

        var kilosExtra = Math.Max(0m, paquete.Peso - KilosBase);
        var flete = Redondear(PrecioBase + kilosExtra * PrecioKiloExtra);
        var tasa = ObtenerTasaRecargo(paquete.ValorDeclarado);
        var recargo = Redondear(flete * tasa);
        var iva = Redondear((flete + recargo) * PorcentajeIva);

        return new Cotizacion(this, volumen, flete, tasa, recargo, iva);
    }

    private decimal ValidarYCalcularVolumen(DatosPaquete paquete)
    {
        if (paquete.ValorDeclarado > ValorMaximo)
            throw new PaqueteNoAdmitidoException("Valor declarado excedido",
                $"El valor declarado supera el máximo permitido de ${Formato(ValorMaximo)}.");

        var volumen = paquete.Volumen;
        if (volumen > VolumenMaximo)
            throw new PaqueteNoAdmitidoException("Volumen excedido",
                $"El volumen supera el máximo permitido de {Formato(VolumenMaximo)} m³.");

        return volumen;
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

        if (anterior != ValorMaximo)
            throw new InvalidOperationException("Los recargos deben terminar en el valor máximo permitido.");
    }

    private decimal ObtenerTasaRecargo(decimal valorDeclarado) =>
        _recargos.Single(r => r.Contiene(valorDeclarado)).Tasa;

    private static decimal Redondear(decimal valor) =>
        decimal.Round(valor, 2, MidpointRounding.AwayFromZero);

    private static string Formato(decimal valor) =>
        valor.ToString("#,0.############################", CultureInfo.GetCultureInfo("es-CO"));
}

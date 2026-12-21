using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.ObjetosDeValor.Envios;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Validaciones;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Unitarias;

public sealed class TarifaPruebas
{
    private readonly Tarifa tarifa = new(1, 45000, 5, 2000, 1.2m, 1500000, 0.19m,
        [
            new Recargo(1, 0, 100000, 0.01m),
            new Recargo(1, 100000, 500000, 0.015m),
            new Recargo(1, 500000, 750000, 0.025m),
            new Recargo(1, 750000, 1000000, 0.03m),
            new Recargo(1, 1000000, 1500000, 0.04m)
        ]);

    public static TheoryData<decimal, decimal, decimal, decimal, decimal,
        decimal, decimal, decimal, decimal, decimal> Ejemplos =>
        new()
        {
            { 4, 0.4m, 0.3m, 0.2m, 80000, 0.024m, 45000, 450, 8635.50m, 54085.50m },
            { 8, 0.5m, 0.5m, 0.4m, 600000, 0.100m, 51000, 1275, 9932.25m, 62207.25m },
            { 15, 1, 1, 1, 1200000, 1.000m, 65000, 2600, 12844, 80444 }
        };

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void CalculaLosImportesDeLaPrueba(decimal peso, decimal largo, decimal ancho,
        decimal alto, decimal valor, decimal volumen, decimal flete,
        decimal recargo, decimal iva, decimal total)
    {
        var paquete = new DatosPaquete(peso, largo, ancho, alto, valor);

        var cobro = tarifa.Cotizar(paquete);

        Assert.Equal(volumen, cobro.Volumen);
        Assert.Equal(flete, cobro.Flete);
        Assert.Equal(recargo / flete, cobro.TasaRecargo);
        Assert.Equal(recargo, cobro.Recargo);
        Assert.Equal(flete + recargo, cobro.Subtotal);
        Assert.Equal(0.19m, cobro.PorcentajeIva);
        Assert.Equal(iva, cobro.Iva);
        Assert.Equal(total, cobro.Total);
    }

    public static TheoryData<decimal, decimal> Fronteras =>
        new()
        {
            { 0.01m, 0.01m }, { 100000, 0.01m }, { 100000.01m, 0.015m },
            { 500000, 0.015m }, { 500000.01m, 0.025m },
            { 750000, 0.025m }, { 750000.01m, 0.03m },
            { 1000000, 0.03m }, { 1000000.01m, 0.04m }, { 1500000, 0.04m }
        };

    [Theory]
    [MemberData(nameof(Fronteras))]
    public void IncluyeElTopeSuperiorDeCadaRango(decimal valor, decimal tasa)
    {
        var paquete = new DatosPaquete(4, 0.4m, 0.3m, 0.2m, valor);
        Assert.Equal(tasa, tarifa.Cotizar(paquete).TasaRecargo);
    }

    [Fact]
    public void PaquetesYCotizacionesConLosMismosDatosSonIgualesPorValor()
    {
        var paquete = new DatosPaquete(4, 0.4m, 0.3m, 0.2m, 80000);
        var equivalente = new DatosPaquete(4, 0.4m, 0.3m, 0.2m, 80000);

        Assert.Equal(paquete, equivalente);
        Assert.Equal(tarifa.Cotizar(paquete), tarifa.Cotizar(equivalente));
    }

    [Fact]
    public void AdmiteLosDosMaximosExactosYCobraElMedioKiloAdicional()
    {
        var paquete = new DatosPaquete(5.5m, 1, 1, 1.2m, 1500000);
        var cobro = tarifa.Cotizar(paquete);

        Assert.Equal(46000m, cobro.Flete);
        Assert.Equal(1.2m, cobro.Volumen);
        Assert.Equal(0.04m, cobro.TasaRecargo);
    }

    [Fact]
    public void ComparaElVolumenAntesDeRedondear()
    {
        var paquete = new DatosPaquete(5, 1.2m, 1.000001m, 1, 125000);
        var error = Assert.Throws<PaqueteNoAdmitidoException>(() => tarifa.Cotizar(paquete));
        Assert.Equal("Volumen excedido", error.Titulo);
    }

    [Fact]
    public void RechazaUnCentavoMasDelMaximoDeclarado()
    {
        var paquete = new DatosPaquete(5, 1, 1, 1, 1500000.01m);
        var error = Assert.Throws<PaqueteNoAdmitidoException>(() => tarifa.Cotizar(paquete));
        Assert.Equal("Valor declarado excedido", error.Titulo);
    }

    [Fact]
    public void RedondeaAlCentavoSuperiorCuandoHayEmpate()
    {
        // El recargo exacto es 450,005. Su importe redondeado debe formar parte del subtotal.
        var cobro = tarifa.Cotizar(new DatosPaquete(5.00025m, 1, 1, 1, 80000));

        Assert.Equal(45000.50m, cobro.Flete);
        Assert.Equal(450.01m, cobro.Recargo);
        Assert.Equal(45450.51m, cobro.Subtotal);
        Assert.Equal(8635.60m, cobro.Iva);
        Assert.Equal(54086.11m, cobro.Total);
    }

    [Theory]
    [InlineData(99999)]
    [InlineData(100001)]
    public void DetectaCrucesYVaciosEntreRangos(int inicio)
    {
        Assert.Throws<InvalidOperationException>(() => new Tarifa(1, 45000, 5, 2000, 1.2m, 500000, 0.19m,
            [new Recargo(1, 0, 100000, 0.01m), new Recargo(1, inicio, 500000, 0.015m)]));
    }

    [Theory]
    [InlineData(499999)]
    [InlineData(500001)]
    public void ElUltimoRecargoDebeTerminarEnElTopeAsegurado(int hasta)
    {
        Assert.Throws<InvalidOperationException>(() =>
            Tarifa.CrearVersion(45000, 5, 2000, 1.2m, 500000, 0.19m, [(0, hasta, 0.01m)]));
    }

    [Fact]
    public void NoPermiteAplicarElRecargoDeOtraVersion()
    {
        var recargoAnterior = new Recargo(1, 0, 500000, 0.01m);
        Assert.Throws<InvalidOperationException>(() =>
            new Tarifa(2, 50000, 5, 2000, 1.2m, 500000, 0.19m, [recargoAnterior]));
    }

    [Fact]
    public void UnaTarifaSinIvaNiRecargoRespetaElFleteFijo()
    {
        var fija = Tarifa.CrearVersion(30000, 3, 0, 1.2m, 500000, 0, [(0, 500000, 0)]);
        var cobro = fija.Cotizar(new DatosPaquete(8, 1, 1, 1, 500000));

        Assert.Equal(30000m, cobro.Total);
        Assert.Equal(0m, cobro.Recargo);
        Assert.Equal(0m, cobro.Iva);
    }

    [Fact]
    public void LasInvariantesSeConservanAunqueSeConstruyaElModeloFueraDeLaApi()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DatosPaquete(0, 1, 1, 1, 10000));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Recargo(1, 100000, 100000, 0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Tarifa(1, -1, 5, 2000, 1.2m, 500000, 0.19m));
    }
}

using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Unitarias;

public class EdicionTarifaPruebas
{
    private readonly ActualizarTarifaVigenteValidador validador = new();
    private readonly ActualizarTarifaVigenteComando propuesta =
        new(1, 45000, 5, 2000, 1.2m, 500000, 0.19m, [new(0, 500000, 0.01m)]);

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void IvaYRecargoFueraDelIntervaloSeInformanPorSeparado(int porcentaje)
    {
        var tasa = porcentaje / 100m;
        var datos = propuesta with { PorcentajeIva = tasa, Recargos = [new(0, 500000, tasa)] };

        var errores = validador.Validate(datos).Errors;

        Assert.Contains(errores, error => error.PropertyName == nameof(datos.PorcentajeIva));
        Assert.Contains(errores, error => error.PropertyName == nameof(datos.Recargos));
    }

    [Fact]
    public void UnElementoNuloEsUnErrorDeRecargos()
    {
        var datos = propuesta with { Recargos = [null!] };

        var error = Assert.Single(validador.Validate(datos).Errors);

        Assert.Equal(nameof(datos.Recargos), error.PropertyName);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 500000)]
    [InlineData(0, 499999)]
    public void RechazaUnRangoVacioOQueNoCubreElValorDeclarado(int desde, int hasta)
    {
        var datos = propuesta with { Recargos = [new(desde, hasta, 0.01m)] };

        var error = Assert.Single(validador.Validate(datos).Errors);

        Assert.Equal(nameof(datos.Recargos), error.PropertyName);
    }

    [Fact]
    public void InformaTodosLosCamposIncompletosSinIntentarOrdenarUnaListaAusente()
    {
        var datos = new ActualizarTarifaVigenteComando(0, 0, 0, -1, 0, 0, 0, null!);

        var campos = validador.Validate(datos).Errors.Select(e => e.PropertyName);

        Assert.Equal(["IdTarifa", "KilosBase", "PrecioBase", "PrecioKiloExtra", "Recargos",
            "ValorMaximo", "VolumenMaximo"], campos.Order());
    }

    [Fact]
    public void AdmiteTramosDesordenadosSiNoHayHuecosYLasTasasIncluyenAmbosExtremos()
    {
        RecargoDto[] recargos = [new(100000, 500000, 1), new(0, 100000, 0)];
        var datos = propuesta with { Recargos = recargos, PorcentajeIva = 0, PrecioKiloExtra = 0 };

        Assert.True(validador.Validate(datos).IsValid);
    }
}

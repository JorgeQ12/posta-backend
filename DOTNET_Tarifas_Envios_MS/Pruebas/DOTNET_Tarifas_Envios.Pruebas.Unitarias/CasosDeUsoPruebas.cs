using Ardalis.Specification;
using DOTNET_Tarifas_Envios.Aplicacion;
using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Comandos.ActualizarTarifaVigente;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DOTNET_Tarifas_Envios.Pruebas.Unitarias;

public sealed class CasosDeUsoPruebas
{
    private readonly Tarifa vigente = new(7, 10000, 3, 1000, 1, 200000, 0.19m,
        [new(7, 100000, 200000, 0.02m), new(7, 0, 100000, 0.01m)]);
    private readonly Tarifa anterior = new(2, 5000, 2, 0, 1, 100000, 0, [new(2, 0, 100000, 0)]);
    private readonly CotizarEnvioConsulta paquete = new(4, 1, 1, 0.5m, 150000);

    private static IRepositorioLectura<Tarifa> Lectura(params Tarifa[] versiones)
    {
        var lectura = new Mock<IRepositorioLectura<Tarifa>>(MockBehavior.Strict);
        lectura.Setup(r => r.FirstOrDefaultAsync(
                It.IsAny<ISpecification<Tarifa, TarifaVigenteDto>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ISpecification<Tarifa, TarifaVigenteDto> consulta, CancellationToken _) =>
                consulta.Evaluate(versiones).FirstOrDefault());
        return lectura.Object;
    }

    [Fact]
    public async Task ConsultaLaUltimaVersionConLosTramosOrdenados()
    {
        var consulta = new ConsultarTarifaVigenteManejador(Lectura(anterior, vigente));

        var resultado = await consulta.Handle(new(), default);

        Assert.Equal(7, resultado.Valor.IdTarifa);
        Assert.Equal([new RecargoDto(0, 100000, 0.01m), new RecargoDto(100000, 200000, 0.02m)],
            resultado.Valor.Recargos);
    }

    [Fact]
    public async Task SinConfiguracionNoSeInventaUnaTarifaParaConsultarNiCotizar()
    {
        var lectura = Lectura();
        var consultar = new ConsultarTarifaVigenteManejador(lectura);
        var cotizar = new CotizarEnvioManejador(lectura);

        await Assert.ThrowsAsync<InvalidOperationException>(() => consultar.Handle(new(), default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => cotizar.Handle(paquete, default));
    }

    [Fact]
    public async Task CotizaElKiloAdicionalConLaVersionVigenteYElSegundoRecargo()
    {
        var manejador = new CotizarEnvioManejador(Lectura(anterior, vigente));

        var cobro = (await manejador.Handle(paquete, default)).Valor;

        Assert.Equal((7, 10000m, 3m, 1000m),
            (cobro.IdTarifa, cobro.PrecioBase, cobro.KilosBase, cobro.PrecioKiloExtra));
        Assert.Equal((0.5m, 11000m, 0.02m, 220m),
            (cobro.Volumen, cobro.Flete, cobro.TasaRecargo, cobro.Recargo));
        Assert.Equal((11220m, 0.19m, 2131.80m, 13351.80m),
            (cobro.Subtotal, cobro.PorcentajeIva, cobro.Iva, cobro.Total));
    }

    [Fact]
    public async Task DistingueUnLimiteComercialDeUnDesbordamientoNumerico()
    {
        var manejador = new CotizarEnvioManejador(Lectura(vigente));

        var exceso = await manejador.Handle(paquete with { ValorDeclarado = 200001 }, default);
        var desborde = await manejador.Handle(paquete with { Peso = decimal.MaxValue }, default);

        Assert.Equal(TipoError.ReglaDeNegocio, exceso.Error!.Tipo);
        Assert.Equal("Valor declarado excedido", exceso.Error.Titulo);
        Assert.Equal(TipoError.Validacion, desborde.Error!.Tipo);
        Assert.Null(desborde.Error.Campos);
    }

    [Fact]
    public async Task LaValidacionAgrupaLosErroresPorCampoAntesDeConsultarElRepositorio()
    {
        var lectura = new Mock<IRepositorioLectura<Tarifa>>(MockBehavior.Strict);
        using var servicios = new ServiceCollection().AgregarAplicacion()
            .AddSingleton(lectura.Object).BuildServiceProvider();
        var mediador = servicios.GetRequiredService<ISender>();

        var resultado = await mediador.Send(new CotizarEnvioConsulta(0, -1, 0, 0, -0.5m));

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        var campos = resultado.Error.Campos!;
        Assert.Equal(["Alto", "Ancho", "Largo", "Peso", "ValorDeclarado"], campos.Keys.Order());
        Assert.Equal(2, campos["ValorDeclarado"].Length);
        Assert.Throws<InvalidOperationException>(() => resultado.Valor);
        lectura.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(7, true)]
    [InlineData(2, false)]
    public async Task SoloAnexaLaVersionSiCoincideConLaLeidaDentroDeLaOperacion(int id, bool guardar)
    {
        var escritura = new Mock<IRepositorioEscritura<Tarifa>>();
        var unidad = new Mock<IUnidadDeTrabajo>();
        using var cancelacion = new CancellationTokenSource();
        var token = cancelacion.Token;
        escritura.Setup(r => r.FirstOrDefaultAsync(It.IsAny<ISpecification<Tarifa, int>>(), token))
            .ReturnsAsync((ISpecification<Tarifa, int> consulta, CancellationToken _) =>
                consulta.Evaluate([anterior, vigente]).First());
        unidad.Setup(u => u.GuardarSiAsync(It.IsAny<Func<CancellationToken, Task<bool>>>(), token))
            .Returns((Func<CancellationToken, Task<bool>> condicion, CancellationToken ct) => condicion(ct));
        using var servicios = new ServiceCollection().AgregarAplicacion()
            .AddSingleton(escritura.Object).AddSingleton(unidad.Object).BuildServiceProvider();
        var propuesta = new ActualizarTarifaVigenteComando(id, 12000, 3, 1000, 1, 200000, 0.19m,
            [new(100000, 200000, 0.04m), new(0, 100000, 0.02m)]);

        var resultado = await servicios.GetRequiredService<ISender>().Send(propuesta, token);

        Assert.Equal(guardar, resultado.EsCorrecto);
        if (guardar)
        {
            escritura.Verify(r => r.Agregar(It.Is<Tarifa>(t =>
                t.PrecioBase == 12000 && t.Recargos.First().Desde == 0 && t.Recargos.Last().Tasa == 0.04m)),
                Times.Once);
            Assert.Equal(propuesta.Recargos.Reverse(), resultado.Valor.Recargos);
        }
        else
        {
            Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
            escritura.Verify(r => r.Agregar(It.IsAny<Tarifa>()), Times.Never);
        }
    }
}

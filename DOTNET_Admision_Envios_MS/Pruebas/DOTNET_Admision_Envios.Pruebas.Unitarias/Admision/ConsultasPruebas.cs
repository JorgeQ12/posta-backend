using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas.Dtos;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using Moq;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Admision;

public class ConsultasPruebas
{
    private static readonly Ciudad Cali = new("76001", "Cali");
    private static readonly Ciudad Bogota = new("11001", "Bogotá");

    private static Envio Guia(string numero, string origen = "AB01", string destino = "CD02") =>
        Envio.Registrar(new(numero), Guid.NewGuid(),
            new(new("CE", origen), "Ana", null, "Ruiz", null, "301", Cali, "Calle 1"),
            new(new("CE", destino), "Luis", null, "Páez", null, "302", Bogota, "Calle 2"),
            new(4, 0.4m, 0.3m, 0.2m, 80000), new(1, 100, 5, 10, 100, 0, 0, 100, 0.19m, 19, 119));

    [Fact]
    public async Task ElCatalogoEstaOrdenadoPorNombreYConservaLosCodigos()
    {
        var repo = new Mock<IRepositorioLectura<Ciudad>>();
        repo.Setup(r => r.ListAsync(It.IsAny<ISpecification<Ciudad, ConsultarCiudadesRespuesta>>(), default))
            .ReturnsAsync((ISpecification<Ciudad, ConsultarCiudadesRespuesta> consulta, CancellationToken _) =>
                consulta.Evaluate([Cali, Bogota]).ToList());
        var resultado = await new ConsultarCiudadesManejador(repo.Object).Handle(new(), default);
        Assert.Equal([new("11001", "Bogotá"), new("76001", "Cali")], resultado.Valor);
    }

    [Fact]
    public async Task LaConsultaExactaDevuelveElCobroHistoricoYDistingueUnaGuiaInexistente()
    {
        var repo = new Mock<IRepositorioLectura<Envio>>();
        repo.Setup(r => r.SingleOrDefaultAsync(It.IsAny<ISingleResultSpecification<Envio, ConsultarEnvioRespuesta>>(), default))
            .ReturnsAsync((ISingleResultSpecification<Envio, ConsultarEnvioRespuesta> criterio, CancellationToken _) =>
                criterio.Evaluate([Guia("1000001"), Guia("1000002")]).SingleOrDefault());
        var consulta = new ConsultarEnvioManejador(repo.Object);
        var guia = (await consulta.Handle(new("1000002"), default)).Valor;
        Assert.Equal("1000002", guia.NumeroGuia);
        Assert.Equal("AB01", guia.Remitente.Documento);
        Assert.Equal("Bogotá", guia.Destinatario.NombreCiudad);
        Assert.Equal(0.024m, guia.Cobro.Volumen);
        Assert.Equal(119m, guia.Cobro.Total);
        Assert.Equal(80000m, guia.Paquete.ValorDeclarado);
        Assert.Equal(TipoError.NoEncontrado, (await consulta.Handle(new("1000003"), default)).Error!.Tipo);
    }

    [Theory]
    [InlineData("CD02", "Calle 2")]
    [InlineData("AB01", "Calle 1")]
    public async Task ElClienteSeTomaDeLaUltimaGuiaYSePrefiereElRemitenteSiSeRepite(string origen, string direccion)
    {
        Envio[] ventas = [Guia("9999999"), Guia("10000000", origen, "AB01")];
        var repo = new Mock<IRepositorioLectura<Envio>>();
        repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<ISpecification<Envio, ConsultarClienteRespuesta>>(), default))
            .ReturnsAsync((ISpecification<Envio, ConsultarClienteRespuesta> criterio, CancellationToken _) =>
                criterio.Evaluate(ventas).FirstOrDefault());
        var consulta = new ConsultarClienteManejador(repo.Object);
        var cliente = (await consulta.Handle(new("CE", "ab01"), default)).Valor;
        Assert.Equal("AB01", cliente.Documento);
        Assert.Equal(direccion, cliente.Direccion);
        Assert.Equal(TipoError.NoEncontrado, (await consulta.Handle(new("Pasaporte", "AB01"), default)).Error!.Tipo);
    }

    [Theory]
    [InlineData(1, null, 3, "10000001")]
    [InlineData(2, "100", 2, "10000000")]
    [InlineData(int.MaxValue, "100", 2, null)]
    public async Task ElReporteFiltraAntesDePaginarYNoPidePaginasFueraDeRango(int pagina, string? prefijo,
        int total, string? esperada)
    {
        Envio[] ventas = [Guia("9999999"), Guia("10000000"), Guia("10000001")];
        var repo = new Mock<IRepositorioLectura<Envio>>();
        repo.Setup(r => r.CountAsync(It.IsAny<ISpecification<Envio>>(), default))
            .ReturnsAsync((ISpecification<Envio> criterio, CancellationToken _) => ventas.Count(criterio.IsSatisfiedBy));
        repo.Setup(r => r.ListAsync(It.IsAny<ISpecification<Envio, Venta>>(), default))
            .ReturnsAsync((ISpecification<Envio, Venta> criterio, CancellationToken _) => criterio.Evaluate(ventas).ToList());
        var respuesta = (await new ConsultarVentasManejador(repo.Object)
            .Handle(new(pagina, pagina == int.MaxValue ? 20 : 1, prefijo), default)).Valor;
        Assert.Equal(total, respuesta.TotalRegistros);
        if (esperada is null)
        {
            Assert.Empty(respuesta.Ventas);
            repo.Verify(r => r.ListAsync(It.IsAny<ISpecification<Envio, Venta>>(), default), Times.Never);
            return;
        }
        var venta = Assert.Single(respuesta.Ventas);
        Assert.Equal(esperada, venta.NumeroGuia);
        Assert.Equal(new Ubicacion("Cali", "Calle 1"), venta.Origen);
        Assert.Equal(new Ubicacion("Bogotá", "Calle 2"), venta.Destino);
    }
}

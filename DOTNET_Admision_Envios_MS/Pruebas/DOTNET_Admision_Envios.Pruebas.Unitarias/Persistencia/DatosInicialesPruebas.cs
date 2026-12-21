using System.Data;
using Ardalis.Specification;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Persistencia.Inicializacion;
using Moq;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Persistencia;

public class DatosInicialesPruebas
{
    [Fact]
    public async Task CompletaLasCapitalesUnaSolaVezYRespetaElConsecutivoEnUso()
    {
        var catalogo = new List<Ciudad> { new("11001", "Bogotá D.C.") };
        var series = new List<Consecutivo>();
        var ciudades = new Mock<IRepositorioEscritura<Ciudad>>();
        ciudades.Setup(r => r.ListAsync(It.IsAny<ISpecification<Ciudad, string>>(), default))
            .ReturnsAsync((ISpecification<Ciudad, string> criterio, CancellationToken _) => criterio.Evaluate(catalogo).ToList());
        ciudades.Setup(r => r.Agregar(It.IsAny<Ciudad>())).Callback<Ciudad>(catalogo.Add);
        var consecutivos = new Mock<IRepositorioEscritura<Consecutivo>>();
        consecutivos.Setup(r => r.AnyAsync(It.IsAny<ISpecification<Consecutivo>>(), default))
            .ReturnsAsync((ISpecification<Consecutivo> criterio, CancellationToken _) => series.Any(criterio.IsSatisfiedBy));
        consecutivos.Setup(r => r.Agregar(It.IsAny<Consecutivo>())).Callback<Consecutivo>(series.Add);
        var unidad = new Mock<IUnidadDeTrabajo>();
        unidad.Setup(u => u.EjecutarAsync(It.IsAny<Func<CancellationToken, Task<int>>>(), default, IsolationLevel.Serializable))
            .Returns((Func<CancellationToken, Task<int>> accion, CancellationToken ct, IsolationLevel _) => accion(ct));
        var iniciales = new DatosIniciales(ciudades.Object, consecutivos.Object, unidad.Object);

        Assert.Equal(32, await iniciales.InsertarFaltantesAsync());
        Assert.Equal(32, catalogo.Select(c => c.IdCiudad).Distinct().Count());
        Assert.Equal("Bogotá D.C.", Assert.Single(catalogo, c => c.IdCiudad == "11001").Nombre);
        Assert.Equal("1000001", Assert.Single(series).SiguienteGuia().Valor);
        Assert.Equal(0, await iniciales.InsertarFaltantesAsync());
        Assert.Equal("1000002", Assert.Single(series).SiguienteGuia().Valor);
    }
}

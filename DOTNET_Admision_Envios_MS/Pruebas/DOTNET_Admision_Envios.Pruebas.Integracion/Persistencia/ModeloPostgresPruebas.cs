using Ardalis.Specification.EntityFrameworkCore;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Clientes;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Reportes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Persistencia;

public class ModeloPostgresPruebas
{
    [Fact]
    public void LasMigracionesSoloCreanLasSeisTablasDeAdmision()
    {
        using var bd = new ContextoEscritura(new DbContextOptionsBuilder<ContextoEscritura>()
            .UseNpgsql("Host=escritura.test").Options);
        var sql = bd.GetService<IMigrator>().GenerateScript();
        foreach (var tabla in new[] { "Ciudades", "Clientes", "HistorialCliente", "Consecutivos", "Guias", "DetalleCobro" })
            Assert.Contains($"CREATE TABLE admision.\"{tabla}\"", sql);
        Assert.DoesNotContain("seguridad.", sql);
        Assert.DoesNotContain("tarifas.", sql);
        Assert.False(bd.Database.HasPendingModelChanges());
    }

    [Fact]
    public void TraduceElReporteYElDetalleAConsultasLocalesDePostgreSql()
    {
        using var bd = new ContextoLectura(new DbContextOptionsBuilder<ContextoLectura>()
            .UseNpgsql("Host=lectura.test").Options);
        var ciudades = bd.Ciudades.WithSpecification(new CiudadesPorNombre()).ToQueryString();
        Assert.Contains("ORDER BY", ciudades);
        var ventas = bd.Guias.WithSpecification(new VentasPorPagina(20, 20)).ToQueryString();
        var detalle = bd.Guias.WithSpecification(new EnvioPorNumero(new NumeroGuia("1000001"))).ToQueryString();
        Assert.Contains("ORDER BY", ventas);
        Assert.Contains("DESC", ventas);
        Assert.Contains("LIMIT", ventas);
        Assert.Contains("OFFSET", ventas);
        Assert.Contains("HistorialCliente", ventas);
        Assert.Contains("DetalleCobro", detalle);
        Assert.Contains("Clientes", detalle);
        Assert.DoesNotContain("tarifas.", detalle);
    }

    [Fact]
    public void LaVersionDeUnaPersonaSeBuscaPorClienteYDatosHistoricos()
    {
        using var bd = new ContextoEscritura(new DbContextOptionsBuilder<ContextoEscritura>()
            .UseNpgsql("Host=escritura.test").Options);
        var ciudad = new Ciudad("11001", "Bogotá");
        var persona = new Persona("CC", "001", "Ana", "Díaz", "301", ciudad.IdCiudad, "Calle 1");
        var cliente = new Cliente(persona.TipoDocumento, persona.Documento);
        var criterio = new HistorialPorDatos(cliente, persona, ciudad);
        var sql = bd.HistorialCliente.WithSpecification(criterio).ToQueryString();
        Assert.Contains("IdCliente", sql);
        Assert.Contains("NombreCiudad", sql);
        Assert.Contains("Direccion", sql);
    }

}

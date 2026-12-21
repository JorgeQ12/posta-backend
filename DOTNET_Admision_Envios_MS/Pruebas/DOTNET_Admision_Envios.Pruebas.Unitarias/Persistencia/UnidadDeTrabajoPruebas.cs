using System.Data;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos.Excepciones;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using DOTNET_Admision_Envios.Persistencia.Transacciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Npgsql;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Persistencia;

public class UnidadDeTrabajoPruebas : IDisposable
{
    private readonly Mock<IDbContextTransaction> transaccion = new();
    private readonly ServiceProvider servicios;
    private readonly ContextoEscritura contexto;
    private readonly UnidadDeTrabajo unidad;

    public UnidadDeTrabajoPruebas()
    {
        var gestor = new Mock<IRelationalTransactionManager>();
        gestor.Setup(g => g.BeginTransactionAsync(IsolationLevel.Serializable, default))
            .ReturnsAsync(transaccion.Object);
        servicios = new ServiceCollection().AddEntityFrameworkNpgsql()
            .AddScoped<IDbContextTransactionManager>(_ => gestor.Object).BuildServiceProvider();
        contexto = new ContextoEscritura(new DbContextOptionsBuilder<ContextoEscritura>()
            .UseNpgsql("Host=local.invalid").UseInternalServiceProvider(servicios).Options);
        unidad = new UnidadDeTrabajo(contexto);
    }

    [Theory]
    [InlineData(PostgresErrorCodes.SerializationFailure, null)]
    [InlineData(PostgresErrorCodes.DeadlockDetected, null)]
    [InlineData(PostgresErrorCodes.UniqueViolation, "IX_Clientes_TipoDocumento_Documento")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "PK_Guias")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "PK_Ciudades")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "IX_Consecutivos_TipoDocumento")]
    public async Task DescartaLosCambiosDelIntentoFallidoYConfirmaUnaSolaVez(string codigo, string? restriccion)
    {
        var intentos = 0;
        var resultado = await unidad.EjecutarAsync(_ =>
        {
            if (++intentos == 1)
            {
                contexto.Ciudades.Add(new("01", "Cali"));
                throw new DbUpdateException("Conflicto", new PostgresException("Conflicto", "ERROR", "ERROR",
                    codigo, constraintName: restriccion));
            }
            Assert.Empty(contexto.ChangeTracker.Entries());
            return Task.FromResult("1000001");
        }, default, IsolationLevel.Serializable);

        Assert.Equal("1000001", resultado);
        Assert.Equal(2, intentos);
        transaccion.Verify(t => t.CommitAsync(default), Times.Once);
        transaccion.Verify(t => t.DisposeAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task OtraRestriccionUnicaSePropagaSinReintentar()
    {
        var error = new PostgresException("Conflicto", "ERROR", "ERROR",
            PostgresErrorCodes.UniqueViolation, constraintName: "OtraClave");
        var recibido = await Assert.ThrowsAsync<PostgresException>(() =>
            unidad.EjecutarAsync<int>(_ => throw error, default, IsolationLevel.Serializable));
        Assert.Same(error, recibido);
        transaccion.Verify(t => t.DisposeAsync(), Times.Once);
        transaccion.Verify(t => t.CommitAsync(default), Times.Never);
    }

    [Fact]
    public async Task AlAgotarCincoReintentosConservaLaCausaSinConfirmar()
    {
        var error = new PostgresException("Conflicto", "ERROR", "ERROR", PostgresErrorCodes.SerializationFailure);
        var recibido = await Assert.ThrowsAsync<ConflictoDeEscrituraException>(() =>
            unidad.EjecutarAsync<int>(_ => throw error, default, IsolationLevel.Serializable));
        Assert.Same(error, recibido.InnerException);
        transaccion.Verify(t => t.DisposeAsync(), Times.Exactly(6));
        transaccion.Verify(t => t.CommitAsync(default), Times.Never);
    }

    public void Dispose()
    {
        contexto.Dispose();
        servicios.Dispose();
    }
}

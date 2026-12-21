using System.Data;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos.Excepciones;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using DOTNET_Admision_Envios.Persistencia.Transacciones;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DOTNET_Admision_Envios.Pruebas.Integracion.Persistencia;

public sealed class UnidadDeTrabajoPruebas : IAsyncLifetime
{
    private readonly ContextoEscritura bd = new(new DbContextOptionsBuilder<ContextoEscritura>()
        .UseSqlite("Data Source=:memory:").Options);

    public async Task InitializeAsync()
    {
        await bd.Database.OpenConnectionAsync();
        await bd.Database.EnsureCreatedAsync();
        bd.Add(Consecutivo.ParaGuias());
        await bd.SaveChangesAsync();
        bd.ChangeTracker.Clear();
    }

    public Task DisposeAsync() => bd.DisposeAsync().AsTask();

    [Theory]
    [InlineData(PostgresErrorCodes.SerializationFailure, null)]
    [InlineData(PostgresErrorCodes.DeadlockDetected, null)]
    [InlineData(PostgresErrorCodes.UniqueViolation, "PK_Guias")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "PK_Ciudades")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "IX_Consecutivos_TipoDocumento")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "IX_Clientes_TipoDocumento_Documento")]
    public async Task ElReintentoDescartaLosCambiosDelPrimerIntento(string codigo, string? restriccion)
    {
        var intentos = 0;
        var unidad = new UnidadDeTrabajo(bd);
        var guia = await unidad.EjecutarAsync(async ct =>
        {
            var contador = await bd.Set<Consecutivo>().SingleAsync(ct);
            var numero = contador.SiguienteGuia();
            if (++intentos == 1)
            {
                // La transacción debe revertirse incluso si la escritura ya llegó a la base de datos.
                await bd.SaveChangesAsync(ct);
                throw new DbUpdateException("Conflicto", new PostgresException("Conflicto", "ERROR", "ERROR",
                    codigo, constraintName: restriccion));
            }
            return numero;
        }, default, IsolationLevel.Serializable);

        Assert.Equal(2, intentos);
        Assert.Equal("1000001", guia.Valor);
        var guardado = await bd.Set<Consecutivo>().AsNoTracking().SingleAsync();
        Assert.Equal(1000001L, guardado.UltimoNumero);
    }

    [Fact]
    public async Task UnConflictoPersistenteNoConsumeElConsecutivo()
    {
        var unidad = new UnidadDeTrabajo(bd);
        await Assert.ThrowsAsync<ConflictoDeEscrituraException>(() => unidad.EjecutarAsync<int>(async ct =>
        {
            var contador = await bd.Set<Consecutivo>().SingleAsync(ct);
            contador.SiguienteGuia();
            throw new PostgresException("Conflicto", "ERROR", "ERROR", PostgresErrorCodes.SerializationFailure);
        }, default, IsolationLevel.Serializable));
        Assert.Equal(1000000L, (await bd.Set<Consecutivo>().AsNoTracking().SingleAsync()).UltimoNumero);
    }

    [Fact]
    public async Task UnErrorDeIntegridadAjenoAlConsecutivoNoSeReintenta()
    {
        var intentos = 0;
        var unidad = new UnidadDeTrabajo(bd);
        await Assert.ThrowsAsync<PostgresException>(() => unidad.EjecutarAsync<int>(_ =>
        {
            intentos++;
            throw new PostgresException("Error de integridad", "ERROR", "ERROR",
                PostgresErrorCodes.UniqueViolation, constraintName: "OtraRestriccion");
        }, default, IsolationLevel.Serializable));
        Assert.Equal(1, intentos);
    }
}

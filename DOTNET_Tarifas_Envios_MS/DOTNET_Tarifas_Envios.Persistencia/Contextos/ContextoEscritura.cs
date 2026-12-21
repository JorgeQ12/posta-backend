using System.Data;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DOTNET_Tarifas_Envios.Persistencia.Contextos;

public sealed class ContextoEscritura(DbContextOptions<ContextoEscritura> opciones) : ContextoBase(opciones), IUnidadDeTrabajo
{
    public Task<int> GuardarCambiosAsync(CancellationToken cancelacion = default) =>
        SaveChangesAsync(cancelacion);

    public async Task<bool> GuardarSiAsync(Func<CancellationToken, Task<bool>> condicion,
        CancellationToken cancelacion = default)
    {
        // La comprobación de la versión y la inserción deben compartir la misma transacción.
        await using var transaccion = Database.IsRelational()
            ? await Database.BeginTransactionAsync(IsolationLevel.Serializable, cancelacion)
            : null;
        try
        {
            if (!await condicion(cancelacion)) return false;
            await GuardarCambiosAsync(cancelacion);
            if (transaccion is not null) await transaccion.CommitAsync(cancelacion);
            return true;
        }
        catch (Exception error) when (error.GetBaseException() is PostgresException
            { SqlState: PostgresErrorCodes.SerializationFailure })
        {
            return false;
        }
    }
}

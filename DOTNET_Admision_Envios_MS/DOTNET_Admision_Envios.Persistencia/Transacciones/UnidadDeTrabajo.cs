using System.Data;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos.Excepciones;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Persistencia.Contextos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DOTNET_Admision_Envios.Persistencia.Transacciones;

public sealed class UnidadDeTrabajo(ContextoEscritura bd) : IUnidadDeTrabajo
{
    private const int MaximoReintentos = 5;

    public async Task<T> EjecutarAsync<T>(Func<CancellationToken, Task<T>> operacion, CancellationToken ct,
        IsolationLevel aislamiento = IsolationLevel.ReadCommitted)
    {
        for (var intento = 0; ; intento++)
        {
            try
            {
                await using var transaccion = await bd.Database.BeginTransactionAsync(aislamiento, ct);
                var resultado = await operacion(ct);
                await bd.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
                return resultado;
            }
            catch (Exception error) when (EsConflictoReversible(error))
            {
                // Solo se repite la parte local cuando PostgreSQL ha descartado la transacción.
                bd.ChangeTracker.Clear();
                if (intento == MaximoReintentos)
                    throw new ConflictoDeEscrituraException(error);

                await Task.Delay(Random.Shared.Next(10, 30) * (1 << intento), ct);
            }
        }
    }

    private static bool EsConflictoReversible(Exception error) => error.GetBaseException() is PostgresException
    {
        SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected
    } or PostgresException
    {
        SqlState: PostgresErrorCodes.UniqueViolation,
        ConstraintName: "IX_Clientes_TipoDocumento_Documento" or "PK_Guias" or "PK_Ciudades" or "IX_Consecutivos_TipoDocumento"
    };
}

using System.Data;

namespace DOTNET_Admision_Envios.Dominio.Comunes.Contratos;

public interface IUnidadDeTrabajo
{
    Task<T> EjecutarAsync<T>(Func<CancellationToken, Task<T>> operacion, CancellationToken ct,
        IsolationLevel aislamiento = IsolationLevel.ReadCommitted);
}

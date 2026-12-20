using Ardalis.Specification;

namespace DOTNET_Seguridad.Dominio.Comunes.Contratos;

public interface IRepositorioEscritura<T> : IReadRepositoryBase<T> where T : class
{
    void Agregar(T entidad);
}

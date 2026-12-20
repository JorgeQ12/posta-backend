using Ardalis.Specification;

namespace DOTNET_Seguridad.Dominio.Comunes.Contratos;

public interface IRepositorioLectura<T> : IReadRepositoryBase<T> where T : class { }

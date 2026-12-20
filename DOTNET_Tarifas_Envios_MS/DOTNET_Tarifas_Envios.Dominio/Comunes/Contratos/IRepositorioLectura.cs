using Ardalis.Specification;

namespace DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;

public interface IRepositorioLectura<T> : IReadRepositoryBase<T> where T : class;

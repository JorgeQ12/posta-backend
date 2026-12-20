using Ardalis.Specification.EntityFrameworkCore;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Persistencia.Contextos;

namespace DOTNET_Admision_Envios.Persistencia.Repositorios;

internal sealed class RepositorioEscritura<T>(ContextoEscritura contexto)
    : RepositoryBase<T>(contexto), IRepositorioEscritura<T> where T : class
{
    public void Agregar(T entidad) => contexto.Set<T>().Add(entidad);
}

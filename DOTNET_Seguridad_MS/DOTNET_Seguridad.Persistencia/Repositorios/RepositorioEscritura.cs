using Ardalis.Specification.EntityFrameworkCore;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Persistencia.Contextos;

namespace DOTNET_Seguridad.Persistencia.Repositorios;

internal sealed class RepositorioEscritura<T>(ContextoEscritura contexto)
    : RepositoryBase<T>(contexto), IRepositorioEscritura<T> where T : class
{
    public void Agregar(T entidad) => contexto.Set<T>().Add(entidad);
}

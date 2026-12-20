using Ardalis.Specification.EntityFrameworkCore;
using DOTNET_Seguridad.Dominio.Comunes.Contratos;
using DOTNET_Seguridad.Persistencia.Contextos;

namespace DOTNET_Seguridad.Persistencia.Repositorios;

internal sealed class RepositorioLectura<T>(ContextoLectura contexto)
    : RepositoryBase<T>(contexto), IRepositorioLectura<T> where T : class;

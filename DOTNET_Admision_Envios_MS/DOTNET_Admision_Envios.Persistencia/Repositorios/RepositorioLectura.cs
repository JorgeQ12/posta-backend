using Ardalis.Specification.EntityFrameworkCore;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Persistencia.Contextos;

namespace DOTNET_Admision_Envios.Persistencia.Repositorios;

internal sealed class RepositorioLectura<T>(ContextoLectura bd)
    : RepositoryBase<T>(bd), IRepositorioLectura<T> where T : class;

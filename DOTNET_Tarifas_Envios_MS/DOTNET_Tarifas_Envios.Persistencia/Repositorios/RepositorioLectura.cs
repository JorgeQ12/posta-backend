using Ardalis.Specification.EntityFrameworkCore;
using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using DOTNET_Tarifas_Envios.Persistencia.Contextos;

namespace DOTNET_Tarifas_Envios.Persistencia.Repositorios;

internal sealed class RepositorioLectura<T>(ContextoLectura contexto)
    : RepositoryBase<T>(contexto), IRepositorioLectura<T> where T : class;

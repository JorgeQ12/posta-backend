using DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;
using Microsoft.EntityFrameworkCore;

namespace DOTNET_Tarifas_Envios.Persistencia.Contextos;

public sealed class ContextoEscritura(DbContextOptions<ContextoEscritura> opciones) : ContextoBase(opciones), IUnidadDeTrabajo
{
    public Task<int> GuardarCambiosAsync(CancellationToken cancelacion = default) =>
        SaveChangesAsync(cancelacion);
}

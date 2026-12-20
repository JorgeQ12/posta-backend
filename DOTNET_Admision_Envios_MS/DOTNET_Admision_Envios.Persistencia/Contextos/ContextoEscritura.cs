using Microsoft.EntityFrameworkCore;

namespace DOTNET_Admision_Envios.Persistencia.Contextos;

public sealed class ContextoEscritura(DbContextOptions<ContextoEscritura> opciones) : ContextoBase(opciones);

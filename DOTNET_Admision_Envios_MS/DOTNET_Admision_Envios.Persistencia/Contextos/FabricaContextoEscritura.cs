using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DOTNET_Admision_Envios.Persistencia.Contextos;

// Permite generar migraciones sin iniciar el servidor ni configurar credenciales de sesión.
public sealed class FabricaContextoEscritura : IDesignTimeDbContextFactory<ContextoEscritura>
{
    public ContextoEscritura CreateDbContext(string[] args)
    {
        const string api = "DOTNET_Admision_Envios.Api";
        var carpeta = File.Exists(api + ".csproj") ? "." : api;
        if (!Directory.Exists(carpeta))
            carpeta = Path.Combine("..", api);

        var archivo = Path.Combine(carpeta, "appsettings.Local.json");
        var configuracion = JsonNode.Parse(File.ReadAllText(archivo), new JsonNodeOptions { PropertyNameCaseInsensitive = true },
            new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        var escritura = configuracion?["ConnectionStrings"]?["Escritura"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(escritura))
            throw new InvalidOperationException("Configura ConnectionStrings:Escritura en appsettings.Local.json de Admisión.");

        var opciones = new DbContextOptionsBuilder<ContextoEscritura>();
        opciones.UseNpgsql(escritura,
            pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", ContextoEscritura.Esquema));
        return new ContextoEscritura(opciones.Options);
    }
}

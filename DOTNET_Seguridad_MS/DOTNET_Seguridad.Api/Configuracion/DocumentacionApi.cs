namespace DOTNET_Seguridad.Api.Configuracion;

internal static class DocumentacionApi
{
    public static void UsarDocumentacionApi(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;

        var contrato = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "openapi.yaml");
        app.UseSwaggerUI(opciones => opciones.SwaggerEndpoint("/openapi.yaml", "Seguridad"));
        app.MapGet("/openapi.yaml", () => Results.File(contrato, "application/yaml"))
            .AllowAnonymous().ExcludeFromDescription();
    }
}

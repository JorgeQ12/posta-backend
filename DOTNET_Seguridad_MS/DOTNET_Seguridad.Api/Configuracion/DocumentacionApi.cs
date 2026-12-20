namespace DOTNET_Seguridad.Api.Configuracion;

internal static class DocumentacionApi
{
    public static void UsarDocumentacionApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
        {
            app.UseSwaggerUI(opciones => opciones.SwaggerEndpoint("/openapi.yaml", "Seguridad"));
            app.MapGet("/openapi.yaml", () => Results.File(
                    Path.Combine(app.Environment.ContentRootPath, "wwwroot", "openapi.yaml"), "application/yaml"))
                .AllowAnonymous().ExcludeFromDescription();
        }
    }
}

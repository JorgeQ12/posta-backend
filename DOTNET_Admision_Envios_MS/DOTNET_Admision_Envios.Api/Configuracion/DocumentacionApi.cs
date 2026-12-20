namespace DOTNET_Admision_Envios.Api.Configuracion;

internal static class DocumentacionApi
{
    public static void UsarDocumentacionApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Docker"))
        {
            app.UseSwaggerUI(opciones => opciones.SwaggerEndpoint("/openapi.yaml", "Admisión"));
            app.MapGet("/openapi.yaml", () => Results.File(
                    Path.Combine(app.Environment.ContentRootPath, "wwwroot", "openapi.yaml"), "application/yaml"))
                .AllowAnonymous().ExcludeFromDescription();
        }
    }
}

namespace DOTNET_Admision_Envios.Api.Configuracion;

internal static class DocumentacionApi
{
    public static void UsarDocumentacionApi(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;

        const string ruta = "/openapi.yaml";
        app.UseSwaggerUI(opciones => opciones.SwaggerEndpoint(ruta, "Admisión"));
        app.MapGet(ruta, () => Results.File(
                Path.Combine(app.Environment.ContentRootPath, "wwwroot", "openapi.yaml"), "application/yaml"))
            .AllowAnonymous().ExcludeFromDescription();
    }
}

namespace DOTNET_Admision_Envios.Api.Errores;

internal static class ManejoErrores
{
    public static void UsarManejoErrores(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages(contexto =>
        {
            var estado = contexto.HttpContext.Response.StatusCode;
            var mensaje = estado switch
            {
                401 => "Inicia sesión para continuar.",
                403 => "Acceso denegado.",
                404 => "No se encontró el recurso.",
                415 => "Se requiere application/json.",
                _ => "No se pudo procesar la solicitud."
            };
            return Results.Problem(statusCode: estado, detail: mensaje).ExecuteAsync(contexto.HttpContext);
        });
    }
}

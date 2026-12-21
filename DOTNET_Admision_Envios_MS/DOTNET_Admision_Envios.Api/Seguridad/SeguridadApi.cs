using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace DOTNET_Admision_Envios.Api.Seguridad;

internal static class SeguridadApi
{
    private const string CookieSesion = "__Host-sesion";

    public static void AgregarSeguridadApi(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var origen = configuracion["OrigenPermitido"];
        if (!Uri.TryCreate(origen, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || uri.GetLeftPart(UriPartial.Authority) != origen)
            throw new InvalidOperationException("Configura OrigenPermitido con el origen HTTPS de la aplicación.");

        servicios.AddScoped<UsuarioActual>();
        servicios.AddScoped<IUsuarioActual>(proveedor => proveedor.GetRequiredService<UsuarioActual>());

        servicios.AddCors(opciones => opciones.AddDefaultPolicy(politica =>
            politica.WithOrigins(origen).WithMethods("GET", "POST").WithHeaders("Content-Type").AllowCredentials()));
        servicios.AddAuthorization(opciones =>
        {
            opciones.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            foreach (var permiso in new[] { Permisos.LeerEnvios, Permisos.LeerVentas, Permisos.RegistrarEnvios })
                opciones.AddPolicy(permiso, politica => politica.RequireAuthenticatedUser().RequireClaim("permiso", permiso));
        });

        servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(opciones =>
        {
            var ruta = configuracion["Jwt:ClavePublica"]
                ?? throw new InvalidOperationException("Falta configurar Jwt:ClavePublica.");
            using var rsa = RSA.Create();
            rsa.ImportFromPem(File.ReadAllText(ruta));
            opciones.MapInboundClaims = false;
            opciones.SaveToken = true;
            opciones.IncludeErrorDetails = false;
            opciones.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = configuracion["Jwt:Emisor"] ?? "DOTNET_Seguridad_MS",
                ValidAudience = "admision",
                IssuerSigningKey = new RsaSecurityKey(rsa.ExportParameters(false)),
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ValidateIssuerSigningKey = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                NameClaimType = "name",
                RoleClaimType = "rol"
            };
            opciones.Events.OnMessageReceived = contexto =>
            {
                var solicitud = contexto.Request;
                if (solicitud.Cookies.TryGetValue(CookieSesion, out var jwt))
                    contexto.Token = jwt;
                else
                    contexto.NoResult();

                return Task.CompletedTask;
            };
            opciones.Events.OnTokenValidated = contexto =>
            {
                if (!Guid.TryParse(contexto.Principal?.FindFirst("sub")?.Value, out var idUsuario) || idUsuario == Guid.Empty)
                    contexto.Fail("No se identificó al operador.");
                else
                    contexto.HttpContext.RequestServices.GetRequiredService<UsuarioActual>().IdUsuario = idUsuario;

                return Task.CompletedTask;
            };
        });
    }

    public static void UsarSeguridadApi(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        app.Use(async (contexto, siguiente) =>
        {
            var solicitud = contexto.Request;
            if (HttpMethods.IsPost(solicitud.Method))
            {
                var origen = app.Configuration["OrigenPermitido"];
                if (string.IsNullOrEmpty(origen) || !string.Equals(solicitud.Headers.Origin, origen, StringComparison.Ordinal))
                {
                    await Results.Problem(statusCode: 403, detail: "Origen no permitido.").ExecuteAsync(contexto);
                    return;
                }
                if (!solicitud.HasJsonContentType())
                {
                    await Results.Problem(statusCode: 415, detail: "Se requiere application/json.").ExecuteAsync(contexto);
                    return;
                }
            }

            contexto.Response.Headers.CacheControl = "no-store";
            await siguiente(contexto);
        });
    }
}

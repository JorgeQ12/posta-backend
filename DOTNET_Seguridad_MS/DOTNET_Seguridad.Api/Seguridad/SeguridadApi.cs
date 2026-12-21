using System.Security.Cryptography;
using DOTNET_Seguridad.Aplicacion.Modulos.Seguridad.Contratos;
using DOTNET_Seguridad.Autenticacion.Opciones;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace DOTNET_Seguridad.Api.Seguridad;

public static class SeguridadApi
{
    public const string CookieSesion = "__Host-sesion";

    public static void AgregarSeguridadApi(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var origen = configuracion["OrigenPermitido"];
        if (!Uri.TryCreate(origen, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || origen != uri.GetLeftPart(UriPartial.Authority))
            throw new InvalidOperationException("Configura OrigenPermitido con el origen HTTPS de la aplicación.");

        servicios.AddCors(cors => cors.AddDefaultPolicy(politica => politica
            .WithOrigins(origen)
            .WithMethods("GET", "POST", "DELETE")
            .WithHeaders("Content-Type")
            .AllowCredentials()));
        servicios.AddHttpContextAccessor();
        servicios.AddScoped<ISesionActual, SesionNavegador>();
        servicios.AddAuthorization(opciones => opciones.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build());

        servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        servicios.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<OpcionesJwt>(ConfigurarJwt)
            .ValidateOnStart();
    }

    private static void ConfigurarJwt(JwtBearerOptions opciones, OpcionesJwt jwt)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(File.ReadAllText(jwt.ClavePublica));
        opciones.MapInboundClaims = false;
        // Seguridad solo necesita los datos validados de la sesión.
        opciones.SaveToken = false;
        opciones.IncludeErrorDetails = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Emisor,
            ValidAudience = "seguridad",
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
            if (contexto.Request.Cookies.TryGetValue(CookieSesion, out var token))
                contexto.Token = token;
            else
                contexto.NoResult();

            return Task.CompletedTask;
        };
        opciones.Events.OnTokenValidated = contexto =>
        {
            if (!Guid.TryParse(contexto.Principal?.FindFirst("sub")?.Value, out var idUsuario) || idUsuario == Guid.Empty)
                contexto.Fail("No se identificó al operador.");
            return Task.CompletedTask;
        };
    }

    public static void UsarSeguridadApi(this WebApplication app)
    {
        app.UseAuthentication();
        // El enrutador puede generar un 415 sin los metadatos de acceso anónimo del inicio de sesión.
        app.Use(async (contexto, siguiente) =>
        {
            var solicitud = contexto.Request;
            if (HttpMethods.IsPost(solicitud.Method) || HttpMethods.IsDelete(solicitud.Method))
            {
                var origen = app.Configuration["OrigenPermitido"];
                if (string.IsNullOrEmpty(origen) || !string.Equals(solicitud.Headers.Origin, origen, StringComparison.Ordinal))
                {
                    await Results.Problem(statusCode: 403, detail: "Origen no permitido.").ExecuteAsync(contexto);
                    return;
                }
                if (HttpMethods.IsPost(solicitud.Method) && !solicitud.HasJsonContentType())
                {
                    await Results.Problem(statusCode: 415, detail: "Se requiere application/json.").ExecuteAsync(contexto);
                    return;
                }
            }

            contexto.Response.Headers.CacheControl = "no-store";
            await siguiente(contexto);
        });
        app.UseAuthorization();
    }
}

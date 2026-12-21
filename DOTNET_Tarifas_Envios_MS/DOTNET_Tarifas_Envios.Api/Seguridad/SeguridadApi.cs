using System.Security.Cryptography;
using DOTNET_Tarifas_Envios.Api.Endpoints.Tarifas.Envios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace DOTNET_Tarifas_Envios.Api.Seguridad;

public static class SeguridadApi
{
    public const string CookieSesion = "__Host-sesion";
    internal const string OrigenNavegador = "OrigenNavegador";

    public static void AgregarSeguridadApi(this IServiceCollection servicios, IConfiguration configuracion)
    {
        var origen = configuracion["OrigenPermitido"];
        if (!Uri.TryCreate(origen, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.GetLeftPart(UriPartial.Authority), origen, StringComparison.Ordinal) || uri.UserInfo.Length != 0)
            throw new InvalidOperationException("Configura OrigenPermitido con el origen HTTPS de la aplicación.");

        servicios.AddCors(opciones => opciones.AddPolicy(OrigenNavegador, politica =>
            politica.WithOrigins(origen).WithMethods("GET", "POST", "PUT").WithHeaders("Content-Type").AllowCredentials()));
        servicios.AddHttpsRedirection(opciones => opciones.HttpsPort = uri.Port);
        servicios.AddAuthorization(opciones =>
        {
            opciones.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            opciones.AddPolicy(Permisos.LeerTarifas, politica => politica
                .RequireAuthenticatedUser()
                .RequireClaim("permiso", Permisos.LeerTarifas));
            opciones.AddPolicy(Permisos.EditarTarifas, politica => politica
                .RequireAuthenticatedUser()
                .RequireClaim("permiso", Permisos.EditarTarifas));
        });

        var jwt = configuracion.GetSection("Jwt").Get<OpcionesJwt>();
        if (jwt is null || !File.Exists(jwt.ClavePublica) || string.IsNullOrWhiteSpace(jwt.Emisor))
            throw new InvalidOperationException("Configura una clave pública y un emisor para validar las sesiones.");

        using var rsa = RSA.Create();
        rsa.ImportFromPem(File.ReadAllText(jwt.ClavePublica));
        var clave = new RsaSecurityKey(rsa.ExportParameters(false));

        servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(opciones =>
        {
            opciones.MapInboundClaims = false;
            opciones.IncludeErrorDetails = false;
            opciones.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Emisor,
                ValidAudience = "tarifas",
                IssuerSigningKey = clave,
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
                else if (!EsCotizacionInterna(contexto.Request))
                    contexto.NoResult();
                return Task.CompletedTask;
            };
            opciones.Events.OnTokenValidated = contexto =>
            {
                if (!Guid.TryParse(contexto.Principal?.FindFirst("sub")?.Value, out var idUsuario) || idUsuario == Guid.Empty)
                    contexto.Fail("No se identificó al operador.");
                return Task.CompletedTask;
            };
        });
    }

    public static void UsarSeguridadApi(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        var origen = app.Configuration["OrigenPermitido"];
        app.Use(async (contexto, siguiente) =>
        {
            var solicitud = contexto.Request;
            if (solicitud.Cookies.ContainsKey(CookieSesion) && solicitud.Headers.ContainsKey("Authorization"))
            {
                await Results.Problem(statusCode: 400, detail: "Usa una sola credencial.").ExecuteAsync(contexto);
                return;
            }

            if (HttpMethods.IsPost(solicitud.Method) || HttpMethods.IsPut(solicitud.Method))
            {
                if (!EsCotizacionInterna(solicitud) && !string.Equals(solicitud.Headers.Origin, origen, StringComparison.Ordinal))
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

    public static void VerificarAutorizacion(this WebApplication app)
    {
        var rutas = ((IEndpointRouteBuilder)app).DataSources.SelectMany(fuente => fuente.Endpoints).OfType<RouteEndpoint>();
        foreach (var ruta in rutas.Where(r => r.RoutePattern.RawText?.StartsWith("/api/", StringComparison.Ordinal) == true))
        {
            if (ruta.Metadata.GetMetadata<IAuthorizeData>() is null || ruta.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                throw new InvalidOperationException($"La ruta {ruta.RoutePattern.RawText} requiere autorización.");
        }
    }

    private static bool EsCotizacionInterna(HttpRequest solicitud) =>
        HttpMethods.IsPost(solicitud.Method) && solicitud.Path == EnvioEndpoints.RutaCotizacion &&
        !solicitud.Cookies.ContainsKey(CookieSesion) &&
        solicitud.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);
}

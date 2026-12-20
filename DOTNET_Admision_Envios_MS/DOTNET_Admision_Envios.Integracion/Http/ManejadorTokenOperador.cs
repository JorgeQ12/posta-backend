using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace DOTNET_Admision_Envios.Integracion.Http;

internal sealed class ManejadorTokenOperador(IHttpContextAccessor contexto) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken ct)
    {
        var http = contexto.HttpContext;
        if (http?.User.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException();

        var token = await http.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            throw new UnauthorizedAccessException();

        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(solicitud, ct);
    }
}

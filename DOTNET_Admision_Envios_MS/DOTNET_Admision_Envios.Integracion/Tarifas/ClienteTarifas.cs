using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Errores;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace DOTNET_Admision_Envios.Integracion.Tarifas;

public sealed class ClienteTarifas(HttpClient cliente, ILogger<ClienteTarifas> registro) : IServicioTarifas
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true
    };

    public async Task<Resultado<Cotizacion>> CotizarAsync(DatosPaquete paquete, CancellationToken ct)
    {
        try
        {
            using var respuesta = await cliente.PostAsJsonAsync("/api/v1/envios/cotizacion", paquete, ct);
            switch (respuesta.StatusCode)
            {
                case HttpStatusCode.OK:
                    var valor = await respuesta.Content.ReadFromJsonAsync<Cotizacion>(Opciones, ct);
                    return valor is null ? Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.NoDisponible)
                        : Resultado<Cotizacion>.Correcto(valor);
                case HttpStatusCode.BadRequest:
                case HttpStatusCode.UnprocessableEntity:
                    var error = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(ct);
                    return Resultado<Cotizacion>.Fallo(respuesta.StatusCode == HttpStatusCode.BadRequest
                        ? ErroresDeCotizacion.DatosInvalidos(error?.Detail)
                        : ErroresDeCotizacion.PaqueteNoAdmitido(error?.Detail));
                case HttpStatusCode.Unauthorized:
                    return Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.SesionVencida);
                case HttpStatusCode.Forbidden:
                    return Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.SinPermiso);
                default:
                    registro.LogWarning("Tarifas respondió con estado {Estado} al cotizar.", (int)respuesta.StatusCode);
                    return Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.NoDisponible);
            }
        }
        catch (UnauthorizedAccessException)
        {
            return Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.SesionVencida);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            registro.LogWarning(ex, "Se agotó el tiempo de espera de Tarifas.");
            return Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.NoDisponible);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            registro.LogWarning(ex, "Falló la consulta del precio del envío.");
            return Resultado<Cotizacion>.Fallo(ErroresDeCotizacion.NoDisponible);
        }
    }
}

using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;

public interface IServicioTarifas
{
    Task<Resultado<Cotizacion>> CotizarAsync(DatosPaquete paquete, CancellationToken ct);
}

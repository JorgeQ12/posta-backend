using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Envios.Consultas.CotizarEnvio;

public sealed record CotizarEnvioConsulta(
    decimal Peso, decimal Largo, decimal Ancho, decimal Alto, decimal ValorDeclarado
) : IRequest<Resultado<CotizarEnvioRespuesta>>;

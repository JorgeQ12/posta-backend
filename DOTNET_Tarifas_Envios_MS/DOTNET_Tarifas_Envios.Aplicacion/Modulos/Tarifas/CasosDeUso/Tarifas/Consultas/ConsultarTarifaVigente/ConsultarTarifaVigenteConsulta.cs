using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.CasosDeUso.Tarifas.Consultas.ConsultarTarifaVigente;

public sealed record ConsultarTarifaVigenteConsulta : IRequest<Resultado<ConsultarTarifaVigenteRespuesta>>;

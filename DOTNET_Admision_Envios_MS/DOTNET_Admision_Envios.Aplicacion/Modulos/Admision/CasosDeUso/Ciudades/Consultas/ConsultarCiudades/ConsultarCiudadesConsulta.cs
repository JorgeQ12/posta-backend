using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Ciudades.Consultas.ConsultarCiudades;

public sealed record ConsultarCiudadesConsulta : IRequest<Resultado<List<ConsultarCiudadesRespuesta>>>;

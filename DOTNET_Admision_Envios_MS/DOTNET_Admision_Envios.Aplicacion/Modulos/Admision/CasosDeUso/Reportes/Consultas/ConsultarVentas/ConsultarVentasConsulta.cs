using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;

public sealed record ConsultarVentasConsulta(int Pagina, int Tamano, string? PrefijoGuia = null)
    : IRequest<Resultado<ConsultarVentasRespuesta>>;

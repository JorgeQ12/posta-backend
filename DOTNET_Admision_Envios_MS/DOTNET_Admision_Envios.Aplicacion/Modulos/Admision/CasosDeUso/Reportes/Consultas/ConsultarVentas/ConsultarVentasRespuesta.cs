using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas.Dtos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;

public sealed record ConsultarVentasRespuesta(int Pagina, int Tamano, int TotalRegistros, IReadOnlyList<Venta> Ventas);

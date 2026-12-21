namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas.Dtos;

public sealed record Venta(string NumeroGuia, DateTimeOffset FechaCreacion, Ubicacion Origen, Ubicacion Destino,
    decimal Peso, decimal ValorDeclarado);

namespace DOTNET_Tarifas_Envios.Dominio.Comunes.Contratos;

public interface IUnidadDeTrabajo
{
    Task<int> GuardarCambiosAsync(CancellationToken cancelacion = default);
}

namespace DOTNET_Seguridad.Dominio.Comunes.Contratos;

public interface IUnidadDeTrabajo
{
    Task<int> GuardarCambiosAsync(CancellationToken cancelacion = default);
}

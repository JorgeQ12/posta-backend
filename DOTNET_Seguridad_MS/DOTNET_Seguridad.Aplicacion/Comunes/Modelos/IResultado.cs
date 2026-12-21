namespace DOTNET_Seguridad.Aplicacion.Comunes.Modelos;

public interface IResultado<TResultado> where TResultado : IResultado<TResultado>
{
    static abstract TResultado Invalido(IDictionary<string, string[]> campos);
}

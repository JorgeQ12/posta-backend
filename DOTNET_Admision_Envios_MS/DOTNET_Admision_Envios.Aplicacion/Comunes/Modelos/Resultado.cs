using System.Diagnostics.CodeAnalysis;

namespace DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;

public sealed class Resultado<T> : IResultado<Resultado<T>>
{
    private readonly T? valor;

    private Resultado(T? valor, Error? error)
    {
        this.valor = valor;
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool EsCorrecto => Error is null;
    public Error? Error { get; }
    public T Valor => EsCorrecto ? valor! : throw new InvalidOperationException("El resultado contiene un error.");

    public static Resultado<T> Correcto(T valor) => new(valor, null);
    public static Resultado<T> Fallo(Error error) => new(default, error ?? throw new ArgumentNullException(nameof(error)));

    public static Resultado<T> Invalido(IDictionary<string, string[]> campos) =>
        Fallo(new Error(TipoError.Validacion, "Datos incorrectos", "Revisa los campos indicados.", campos));
}

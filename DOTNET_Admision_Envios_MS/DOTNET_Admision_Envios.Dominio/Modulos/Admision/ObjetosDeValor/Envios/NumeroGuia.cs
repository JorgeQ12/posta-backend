namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

public readonly record struct NumeroGuia
{
    public const long Inicial = 1_000_001;
    public long Valor { get; }

    public NumeroGuia(long valor)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(valor, Inicial);
        Valor = valor;
    }
}

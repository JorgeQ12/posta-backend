namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

public sealed record Paquete
{
    public decimal Peso { get; private init; }
    public decimal Largo { get; private init; }
    public decimal Ancho { get; private init; }
    public decimal Alto { get; private init; }
    public decimal ValorDeclarado { get; private init; }
    public decimal Volumen => Largo * Ancho * Alto;

    public Paquete(decimal peso, decimal largo, decimal ancho, decimal alto, decimal valorDeclarado)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(peso);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(largo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ancho);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(alto);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(valorDeclarado);
        (Peso, Largo, Ancho, Alto, ValorDeclarado) = (peso, largo, ancho, alto, valorDeclarado);
    }
}

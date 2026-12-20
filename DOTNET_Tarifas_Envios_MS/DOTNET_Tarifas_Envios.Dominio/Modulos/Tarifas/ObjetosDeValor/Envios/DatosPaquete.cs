namespace DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.ObjetosDeValor.Envios;

public sealed record DatosPaquete
{
    public decimal Peso { get; }
    public decimal Largo { get; }
    public decimal Ancho { get; }
    public decimal Alto { get; }
    public decimal ValorDeclarado { get; }
    public decimal Volumen => Largo * Ancho * Alto;

    public DatosPaquete(decimal peso, decimal largo, decimal ancho, decimal alto, decimal valorDeclarado)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(peso);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(largo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ancho);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(alto);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(valorDeclarado);

        Peso = peso;
        Largo = largo;
        Ancho = ancho;
        Alto = alto;
        ValorDeclarado = valorDeclarado;
    }
}

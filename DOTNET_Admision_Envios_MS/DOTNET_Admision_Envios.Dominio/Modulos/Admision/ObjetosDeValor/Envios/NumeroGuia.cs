using System.Globalization;

namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

public sealed record NumeroGuia
{
    public const long ConsecutivoInicial = 1_000_001;
    public static readonly string Inicial = ConsecutivoInicial.ToString(CultureInfo.InvariantCulture);
    public static readonly string Maximo = long.MaxValue.ToString(CultureInfo.InvariantCulture);
    public static int LongitudMaxima => Maximo.Length;
    public string Valor { get; }

    public NumeroGuia(string valor)
    {
        if (!EsValido(valor))
            throw new ArgumentOutOfRangeException(nameof(valor), $"La guía debe estar entre {Inicial} y {Maximo}.");
        Valor = valor;
    }

    public static bool EsValido(string? valor) =>
        valor is not null && valor.Length >= Inicial.Length && EsPrefijoValido(valor) &&
        (valor.Length > Inicial.Length || string.CompareOrdinal(valor, Inicial) >= 0);

    public static bool EsPrefijoValido(string? prefijo) =>
        prefijo is { Length: >= 3 } && prefijo.Length <= LongitudMaxima &&
        prefijo[0] != '0' && prefijo.All(char.IsAsciiDigit) &&
        (prefijo.Length < LongitudMaxima || string.CompareOrdinal(prefijo, Maximo) <= 0);
}

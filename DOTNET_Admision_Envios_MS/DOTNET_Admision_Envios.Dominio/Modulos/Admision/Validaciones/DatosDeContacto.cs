using System.Text.RegularExpressions;

namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.Validaciones;

public static partial class DatosDeContacto
{
    public const int LongitudMaximaDireccion = 150;

    public static bool NombreValido(string? nombre) => nombre is not null && Letras().IsMatch(nombre);
    public static bool NombreOpcionalValido(string? nombre) => nombre is null || NombreValido(nombre);
    public static bool TelefonoValido(string? telefono) =>
        !string.IsNullOrEmpty(telefono) && telefono.All(char.IsAsciiDigit);
    public static bool DireccionValida(string? direccion) =>
        direccion is { Length: <= LongitudMaximaDireccion }
        && direccion.Any(char.IsLetterOrDigit) && Direccion().IsMatch(direccion);

    [GeneratedRegex(@"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ]+\z")]
    private static partial Regex Letras();

    [GeneratedRegex(@"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ0-9 #.,/°º-]+\z")]
    private static partial Regex Direccion();
}

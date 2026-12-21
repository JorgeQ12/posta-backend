using DOTNET_Seguridad.Dominio.Modulos.Seguridad.Enumeraciones;

namespace DOTNET_Seguridad.Dominio.Modulos.Seguridad.Autorizacion;

public static class Permisos
{
    private static readonly string[] Lectura = ["envios.leer", "ventas.leer", "tarifas.leer"];

    public static string[] Para(RolUsuario rol) => rol switch
    {
        RolUsuario.Consulta => [.. Lectura],
        RolUsuario.Operador => [.. Lectura, "envios.registrar", "tarifas.editar"],
        _ => throw new ArgumentOutOfRangeException(nameof(rol))
    };
}

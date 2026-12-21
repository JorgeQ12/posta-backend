namespace DOTNET_Admision_Envios.Api.Seguridad;

internal sealed class UsuarioActual : IUsuarioActual
{
    private Guid? idUsuario;

    public Guid IdUsuario
    {
        get => idUsuario ?? throw new InvalidOperationException("La solicitud requiere un usuario autenticado.");
        internal set => idUsuario = value;
    }
}

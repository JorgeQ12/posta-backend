using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Validaciones;

namespace DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

public sealed class HistorialCliente
{
    public long IdHistorial { get; private set; }
    public long IdCliente { get; private init; }
    public Cliente Cliente { get; private init; } = null!;
    public string PrimerNombre { get; private init; } = null!;
    public string? SegundoNombre { get; private init; }
    public string PrimerApellido { get; private init; } = null!;
    public string? SegundoApellido { get; private init; }
    public string Telefono { get; private init; } = null!;
    public string IdCiudad { get; private init; } = null!;
    public string NombreCiudad { get; private init; } = null!;
    public string Direccion { get; private init; } = null!;
    public DateTimeOffset FechaCreacion { get; private set; }

    private HistorialCliente() { }

    public HistorialCliente(Cliente cliente, string primerNombre, string? segundoNombre, string primerApellido,
        string? segundoApellido, string telefono, Ciudad ciudad, string direccion)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        ArgumentNullException.ThrowIfNull(ciudad);
        if (!DatosDeContacto.NombreValido(primerNombre) || !DatosDeContacto.NombreOpcionalValido(segundoNombre)
            || !DatosDeContacto.NombreValido(primerApellido) || !DatosDeContacto.NombreOpcionalValido(segundoApellido))
            throw new ArgumentException("El nombre y el apellido deben estar completos y contener solo letras.");
        if (!DatosDeContacto.TelefonoValido(telefono))
            throw new ArgumentException("El teléfono debe contener solo dígitos.", nameof(telefono));
        if (!DatosDeContacto.DireccionValida(direccion))
            throw new ArgumentException("La dirección no es válida.", nameof(direccion));

        Cliente = cliente;
        IdCliente = cliente.IdCliente;
        PrimerNombre = primerNombre;
        SegundoNombre = segundoNombre;
        PrimerApellido = primerApellido;
        SegundoApellido = segundoApellido;
        Telefono = telefono;
        IdCiudad = ciudad.IdCiudad;
        NombreCiudad = ciudad.Nombre;
        Direccion = direccion;
    }
}

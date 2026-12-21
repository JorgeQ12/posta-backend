using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Admision;

public class ClientePruebas
{
    [Theory]
    [InlineData("CC", "0000123", "0000123")]
    [InlineData("NIT", "001234567", "001234567")]
    [InlineData("CE", "aB001", "AB001")]
    [InlineData("Pasaporte", "00pq9", "00PQ9")]
    public void LaIdentificacionConservaLosCerosYNormalizaLasLetras(string tipo, string documento, string esperado)
    {
        var cliente = new Cliente(tipo, documento);
        Assert.Equal(esperado, cliente.Documento);
    }

    [Theory]
    [InlineData("NIT", "123-A")]
    [InlineData("CC", "")]
    [InlineData("CC", "１２３")]
    [InlineData("CE", "AB 123")]
    [InlineData("Otro", "123")]
    public void ElDocumentoDebeCorresponderAlTipoDeIdentificacion(string tipo, string documento) =>
        Assert.Throws<ArgumentException>(() => new Cliente(tipo, documento));

    [Theory]
    [InlineData("", null, "Pérez", null, "301", "Calle 1")]
    [InlineData("Ana", "M.", "Pérez", null, "301", "Calle 1")]
    [InlineData("Ana", null, "12", null, "301", "Calle 1")]
    [InlineData("Ana", "María", "Pérez", "López\n", "301", "Calle 1")]
    [InlineData("Ana", null, "Pérez", null, "", "Calle 1")]
    [InlineData("Ana", null, "Pérez", null, "301a", "Calle 1")]
    [InlineData("Ana", null, "Pérez", null, "301", "###")]
    [InlineData("Ana", null, "Pérez", null, "301", "Calle 1\n")]
    public void ElHistorialNoAdmiteDatosDeContactoInvalidos(string nombre, string? segundoNombre,
        string apellido, string? segundoApellido, string telefono, string direccion)
    {
        var cliente = new Cliente("CC", "123");
        var ciudad = new Ciudad("11001", "Bogotá");
        Assert.Throws<ArgumentException>(() => new HistorialCliente(cliente, nombre, segundoNombre,
            apellido, segundoApellido, telefono, ciudad, direccion));
    }
}

using DOTNET_Admision_Envios.Aplicacion;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Consultas.ConsultarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Reportes.Consultas.ConsultarVentas;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Admision;

public class ValidacionPruebas
{
    [Theory]
    [InlineData(null, false, false)]
    [InlineData("12", false, false)]
    [InlineData("100", true, false)]
    [InlineData("1000000", true, false)]
    [InlineData("1000001", true, true)]
    [InlineData("01000001", false, false)]
    [InlineData("123456A", false, false)]
    [InlineData("9223372036854775807", true, true)]
    [InlineData("9223372036854775808", false, false)]
    [InlineData("10000000000000000000", false, false)]
    public void LaBusquedaPorPrefijoYLaConsultaExactaTienenLimitesDistintos(string? texto, bool prefijo, bool guia)
    {
        Assert.Equal(prefijo, NumeroGuia.EsPrefijoValido(texto));
        Assert.Equal(guia, new ConsultarEnvioValidador().Validate(new ConsultarEnvioConsulta(texto!)).IsValid);
        if (guia) Assert.Equal(texto, new NumeroGuia(texto!).Valor);
        else Assert.Throws<ArgumentOutOfRangeException>(() => new NumeroGuia(texto!));
    }

    [Fact]
    public void UnaVentaNecesitaOperadorYMagnitudesPositivas()
    {
        Assert.Throws<ArgumentException>("operador", () =>
            Envio.Registrar(new NumeroGuia("1000001"), Guid.Empty, null!, null!, null!, null!));
        Assert.Throws<ArgumentOutOfRangeException>("peso", () => new Paquete(0, 1, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>("largo", () => new Paquete(1, 0, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>("ancho", () => new Paquete(1, 1, -1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>("alto", () => new Paquete(1, 1, 1, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>("valorDeclarado", () => new Paquete(1, 1, 1, 1, 0));
    }

    [Fact]
    public void LaValidacionDelRegistroSeparaPersonasYConservaTodosLosErroresDelPaquete()
    {
        var persona = new Persona("CE", "AB001", "Ángela", "Peña", "301", "01", new string('A', 150));
        var comando = new RegistrarEnvioComando(persona, persona, new(1, 1, 1, 1, 1), 0, Guid.NewGuid());
        var validador = new RegistrarEnvioValidador();
        Assert.True(validador.Validate(comando).IsValid);

        var errores = validador.Validate(comando with
        {
            Remitente = persona with { TipoDocumento = "Otro", Direccion = persona.Direccion + "A" },
            Destinatario = persona with { SegundoApellido = "-", IdCiudad = "" },
            Paquete = new(0, -1, 0, 0, 12.5m),
            TotalAceptado = -1
        }).Errors.Select(e => e.PropertyName).ToHashSet();
        Assert.True(errores.SetEquals(["Remitente.TipoDocumento", "Remitente.Documento", "Remitente.Direccion",
            "Destinatario.SegundoApellido", "Destinatario.IdCiudad", "Paquete.Peso", "Paquete.Largo",
            "Paquete.Ancho", "Paquete.Alto", "Paquete.ValorDeclarado", "TotalAceptado"]));
    }

    [Fact]
    public async Task ElCanalDeValidacionDetieneConsultasInvalidasYEntregaLasValidasAlManejador()
    {
        using var servicios = new ServiceCollection().AddLogging().AgregarAplicacion().BuildServiceProvider();
        var canal = servicios.GetRequiredService<IPipelineBehavior<ConsultarVentasConsulta, Resultado<ConsultarVentasRespuesta>>>();
        var fallo = await canal.Handle(new(0, -1, "01"), _ => throw new InvalidOperationException(), default);
        Assert.Equal(TipoError.Validacion, fallo.Error!.Tipo);
        Assert.Equal(["Pagina", "PrefijoGuia", "Tamano"], fallo.Error.Campos!.Keys.Order());
        Assert.Throws<InvalidOperationException>(() => fallo.Valor);
        var respuesta = Resultado<ConsultarVentasRespuesta>.Correcto(new(1, 20, 0, []));
        foreach (var prefijo in new[] { null, "", "123" })
            Assert.Same(respuesta, await canal.Handle(new(1, 20, prefijo), _ => Task.FromResult(respuesta), default));
    }

    [Fact]
    public void LaConsultaDeClienteExigeQueElDocumentoCorrespondaAlTipo()
    {
        var validador = new ConsultarClienteValidador();
        Assert.False(validador.Validate(new ConsultarClienteConsulta("CC", "AB001")).IsValid);
        Assert.True(validador.Validate(new ConsultarClienteConsulta("CE", "AB001")).IsValid);
    }
}

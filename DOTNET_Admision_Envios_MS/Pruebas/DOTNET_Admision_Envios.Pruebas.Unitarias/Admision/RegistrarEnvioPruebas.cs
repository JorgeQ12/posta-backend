using System.Data;
using Ardalis.Specification;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos.Excepciones;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Errores;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;
using Moq;

namespace DOTNET_Admision_Envios.Pruebas.Unitarias.Admision;

public class RegistrarEnvioPruebas
{
    private static readonly Persona Ana = new("CC", "000123", "Ana", "Páez", "3101234567", "11001", "Calle 10 # 10-12");
    private static readonly Persona Luis = new("Pasaporte", "AB012", "Luis", "Peña", "3017654321", "05001", "Cra 1 # 2-3");
    private static readonly RegistrarEnvioComando Solicitud = new(Ana, Luis, new(4, 0.4m, 0.3m, 0.2m, 80000), 54085.50m, Guid.NewGuid());

    [Fact]
    public async Task AlConfirmar_ConservaElDesgloseDelServicioYLosDatosOriginales()
    {
        var datos = new Escenario();
        var respuesta = (await datos.Manejador.Handle(Solicitud, default)).Valor;
        Assert.Equal("1000001", respuesta.NumeroGuia);
        Assert.Equal("000123", respuesta.Remitente.Documento);
        Assert.Equal("Bogotá", respuesta.Remitente.NombreCiudad);
        Assert.Equal("Medellín", respuesta.Destinatario.NombreCiudad);
        Assert.Equal(54085.50m, respuesta.Cobro.Total);
        Assert.Equal(0.024m, respuesta.Cobro.Volumen);
        Assert.Equal(8635.50m, respuesta.Cobro.Iva);
        Assert.Equal(Solicitud.IdUsuario, datos.Guardado!.IdUsuario);
        Assert.Equal(45000m, datos.Guardado.Cobro.PrecioBase);
        Assert.Equal(1, datos.Guardado.Cobro.IdTarifa);
    }

    [Fact]
    public async Task SiElPrecioCambio_DevuelveElNuevoTotalSinAbrirTransaccion()
    {
        var datos = new Escenario();
        var resultado = await datos.Manejador.Handle(Solicitud with { TotalAceptado = 1 }, default);
        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        var cobro = Assert.IsType<CobroRespuesta>(resultado.Error.Datos!["cotizacion"]);
        Assert.Equal(54085.50m, cobro.Total);
        Assert.False(datos.AbrioTransaccion);
    }

    [Fact]
    public async Task SiSeAgotanLosIntentosNoSugiereOtraCotizacion()
    {
        var datos = new Escenario { Conflicto = true };
        var resultado = await datos.Manejador.Handle(Solicitud, default);
        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Null(resultado.Error.Datos);
        Assert.Contains("reporte de ventas", resultado.Error.Detalle);
        Assert.Null(datos.Guardado);
    }

    [Theory]
    [InlineData(TipoError.ReglaDeNegocio)]
    [InlineData(TipoError.NoDisponible)]
    public async Task CuandoFallaLaCotizacion_NoConsumeGuia(TipoError tipo)
    {
        var datos = new Escenario
        {
            Error = tipo == TipoError.ReglaDeNegocio
                ? ErroresDeCotizacion.PaqueteNoAdmitido("Volumen excedido")
                : ErroresDeCotizacion.NoDisponible
        };
        var resultado = await datos.Manejador.Handle(Solicitud, default);
        Assert.Same(datos.Error, resultado.Error);
        Assert.False(datos.AbrioTransaccion);
        Assert.Null(datos.Guardado);
    }

    [Theory]
    [InlineData(true, "remitente.idCiudad")]
    [InlineData(false, "destinatario.idCiudad")]
    public async Task SiLaCiudadNoExiste_SeRechazaAntesDeCotizar(bool origen, string campo)
    {
        var datos = new Escenario();
        var solicitud = origen
            ? Solicitud with { Remitente = Ana with { IdCiudad = "00000" } }
            : Solicitud with { Destinatario = Luis with { IdCiudad = "00000" } };
        var resultado = await datos.Manejador.Handle(solicitud, default);
        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Equal(campo, Assert.Single(resultado.Error.Campos!).Key);
        Assert.False(datos.ConsultoTarifas);
    }

    [Theory]
    [InlineData("11001", "remitente.idCiudad")]
    [InlineData("05001", "destinatario.idCiudad")]
    public async Task AlDesaparecerUnaCiudadDuranteLaCotizacionNoSeGuardaLaGuia(string codigo, string campo)
    {
        var datos = new Escenario { CiudadRetirada = codigo };
        var resultado = await datos.Manejador.Handle(Solicitud, default);

        Assert.True(datos.ConsultoTarifas);
        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
        Assert.Equal(campo, Assert.Single(resultado.Error.Campos!).Key);
        Assert.Null(datos.Guardado);
    }

    [Fact]
    public void ElValorDeclaradoSeRecibeEnPesosEnteros()
    {
        var datos = Solicitud with { Paquete = Solicitud.Paquete with { ValorDeclarado = 12000.01m } };
        var error = Assert.Single(new RegistrarEnvioValidador().Validate(datos).Errors);
        Assert.Equal("Paquete.ValorDeclarado", error.PropertyName);
    }

    [Fact]
    public void RechazaDatosInvalidosEnAmbasPersonasYElPaquete()
    {
        var datos = Solicitud with
        {
            Remitente = Ana with { Documento = "CC123", PrimerNombre = "Ana1", Telefono = "310 123", Direccion = "###" },
            Destinatario = Luis with { SegundoApellido = "2", SegundoNombre = "a-b", Documento = "A-3" },
            Paquete = Solicitud.Paquete with { Peso = 0, Ancho = -1 }
        };
        var fallos = new RegistrarEnvioValidador().Validate(datos).Errors.Select(e => e.PropertyName).ToArray();
        Assert.Contains("Remitente.Documento", fallos);
        Assert.Contains("Remitente.PrimerNombre", fallos);
        Assert.Contains("Remitente.Telefono", fallos);
        Assert.Contains("Remitente.Direccion", fallos);
        Assert.Contains("Destinatario.SegundoApellido", fallos);
        Assert.Contains("Destinatario.SegundoNombre", fallos);
        Assert.Contains("Destinatario.Documento", fallos);
        Assert.Contains("Paquete.Peso", fallos);
        Assert.Contains("Paquete.Ancho", fallos);
    }

    [Fact]
    public void ElDominioRechazaGuiasAnterioresAlInicioYMedidasNulas()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NumeroGuia("1000000"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Paquete(4, 0, 1, 1, 80000));
    }

    [Theory]
    [InlineData("Calle 10 # 10-12", true)]
    [InlineData("Carrera 2 # 1-30", false)]
    public async Task ElRemitentePuedeSerDestinatarioConLaMismaDireccionOConOtra(string direccion, bool mismosDatos)
    {
        var datos = new Escenario();
        var solicitud = Solicitud with { Destinatario = Ana with { Direccion = direccion } };
        await datos.Manejador.Handle(solicitud, default);

        var guia = datos.Guardado!;
        Assert.Same(guia.Remitente.Cliente, guia.Destinatario.Cliente);
        Assert.Equal(mismosDatos, ReferenceEquals(guia.Remitente, guia.Destinatario));
        Assert.Equal(direccion, guia.Destinatario.Direccion);
    }

    [Fact]
    public void ElConsecutivoAvanzaUnaVezPorGuia()
    {
        var consecutivo = Consecutivo.ParaGuias();
        Assert.Equal("1000001", consecutivo.SiguienteGuia().Valor);
        Assert.Equal("1000002", consecutivo.SiguienteGuia().Valor);
        Assert.Equal(1000002, consecutivo.UltimoNumero);
    }

    private sealed class Escenario : IServicioTarifas, IUnidadDeTrabajo
    {
        public RegistrarEnvioManejador Manejador { get; }
        public Error? Error { get; init; }
        public bool Conflicto { get; init; }
        public string? CiudadRetirada { get; init; }
        public bool AbrioTransaccion { get; private set; }
        public bool ConsultoTarifas { get; private set; }
        public Envio? Guardado { get; private set; }

        public Escenario()
        {
            Ciudad[] catalogo = [new("11001", "Bogotá"), new("05001", "Medellín")];
            var ciudades = new Mock<IRepositorioEscritura<Ciudad>>();
            ciudades.Setup(r => r.AnyAsync(It.IsAny<ISpecification<Ciudad>>(), default))
                .ReturnsAsync((ISpecification<Ciudad> criterio, CancellationToken _) => catalogo.Any(criterio.IsSatisfiedBy));
            ciudades.Setup(r => r.SingleOrDefaultAsync(It.IsAny<ISingleResultSpecification<Ciudad>>(), default))
                .ReturnsAsync((ISingleResultSpecification<Ciudad> criterio, CancellationToken _) =>
                    catalogo.SingleOrDefault(c => c.IdCiudad != CiudadRetirada && criterio.IsSatisfiedBy(c)));
            var consecutivos = new Mock<IRepositorioEscritura<Consecutivo>>();
            consecutivos.Setup(r => r.SingleOrDefaultAsync(It.IsAny<ISingleResultSpecification<Consecutivo>>(), default))
                .Callback(() => Assert.True(AbrioTransaccion))
                .ReturnsAsync(Consecutivo.ParaGuias());
            var envios = new Mock<IRepositorioEscritura<Envio>>();
            envios.Setup(r => r.Agregar(It.IsAny<Envio>())).Callback<Envio>(guia => Guardado = guia);
            Manejador = new(this, ciudades.Object, Mock.Of<IRepositorioEscritura<Cliente>>(),
                Mock.Of<IRepositorioEscritura<HistorialCliente>>(), consecutivos.Object, envios.Object, this);
        }

        public Task<Resultado<Cotizacion>> CotizarAsync(DatosPaquete paquete, CancellationToken ct)
        {
            Assert.False(AbrioTransaccion);
            ConsultoTarifas = true;
            return Task.FromResult(Error is null
                ? Resultado<Cotizacion>.Correcto(new(1, 45000, 5, 2000, 0.024m, 45000, 0.01m, 450, 45450, 0.19m, 8635.50m, 54085.50m))
                : Resultado<Cotizacion>.Fallo(Error));
        }

        public Task<T> EjecutarAsync<T>(Func<CancellationToken, Task<T>> operacion, CancellationToken ct, IsolationLevel aislamiento)
        {
            AbrioTransaccion = true;
            Assert.Equal(IsolationLevel.Serializable, aislamiento);
            if (Conflicto) throw new ConflictoDeEscrituraException(new Exception());
            return operacion(ct);
        }
    }
}

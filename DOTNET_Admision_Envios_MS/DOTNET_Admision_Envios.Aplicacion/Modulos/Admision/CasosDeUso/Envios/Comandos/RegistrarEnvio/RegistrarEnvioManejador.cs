using System.Data;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos.Excepciones;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Dtos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio.Errores;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Contratos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Clientes;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comandos.RegistrarEnvio;

public sealed class RegistrarEnvioManejador(
    IServicioTarifas tarifas,
    IRepositorioEscritura<Ciudad> ciudades,
    IRepositorioEscritura<Cliente> clientes,
    IRepositorioEscritura<HistorialCliente> historiales,
    IRepositorioEscritura<Consecutivo> consecutivos,
    IRepositorioEscritura<Envio> envios,
    IUnidadDeTrabajo unidad) : IRequestHandler<RegistrarEnvioComando, Resultado<RegistrarEnvioRespuesta>>
{
    public async Task<Resultado<RegistrarEnvioRespuesta>> Handle(RegistrarEnvioComando solicitud, CancellationToken ct)
    {
        // Descarta ciudades desconocidas antes de cotizar. La transacción vuelve a leerlas para guardar sus nombres vigentes.
        var origen = new CiudadPorCodigo(solicitud.Remitente.IdCiudad);
        var destinoDistinto = solicitud.Destinatario.IdCiudad == solicitud.Remitente.IdCiudad
            ? null
            : new CiudadPorCodigo(solicitud.Destinatario.IdCiudad);
        if (!await ciudades.AnyAsync(origen, ct))
            return Resultado<RegistrarEnvioRespuesta>.Fallo(ErroresRegistroEnvio.CiudadDesconocida("remitente.idCiudad"));
        if (destinoDistinto is not null && !await ciudades.AnyAsync(destinoDistinto, ct))
            return Resultado<RegistrarEnvioRespuesta>.Fallo(ErroresRegistroEnvio.CiudadDesconocida("destinatario.idCiudad"));

        var paquete = solicitud.Paquete.CrearPaquete();
        var calculo = await tarifas.CotizarAsync(solicitud.Paquete, ct);
        if (!calculo.EsCorrecto)
            return Resultado<RegistrarEnvioRespuesta>.Fallo(calculo.Error);
        var cotizacion = calculo.Valor;
        if (solicitud.TotalAceptado != cotizacion.Total)
            return Resultado<RegistrarEnvioRespuesta>.Fallo(ErroresDeCotizacion.PrecioActualizado(cotizacion.Desglose()));

        try
        {
            // Un reintento de escritura reutiliza la cotización aceptada.
            var registro = await unidad.EjecutarAsync(async cancelacion =>
            {
                var ciudadOrigen = await ciudades.SingleOrDefaultAsync(origen, cancelacion);
                if (ciudadOrigen is null)
                    return Resultado<Envio>.Fallo(ErroresRegistroEnvio.CiudadDesconocida("remitente.idCiudad"));
                var ciudadDestino = destinoDistinto is null
                    ? ciudadOrigen
                    : await ciudades.SingleOrDefaultAsync(destinoDistinto, cancelacion);
                if (ciudadDestino is null)
                    return Resultado<Envio>.Fallo(ErroresRegistroEnvio.CiudadDesconocida("destinatario.idCiudad"));

                var remitente = await ObtenerHistorialAsync(solicitud.Remitente, ciudadOrigen, cancelacion);
                var destinatario = await ObtenerHistorialAsync(solicitud.Destinatario, ciudadDestino, cancelacion, remitente);
                var consecutivo = await consecutivos.SingleOrDefaultAsync(new ConsecutivoDeGuia(), cancelacion)
                    ?? throw new InvalidOperationException("Falta el consecutivo de guías.");
                var guia = Envio.Registrar(consecutivo.SiguienteGuia(), solicitud.IdUsuario,
                    remitente, destinatario, paquete, cotizacion.CrearDetalle());
                envios.Agregar(guia);
                return Resultado<Envio>.Correcto(guia);
            }, ct, IsolationLevel.Serializable);

            // PostgreSQL genera la fecha y los identificadores al confirmar.
            return registro.EsCorrecto
                ? Resultado<RegistrarEnvioRespuesta>.Correcto(RegistrarEnvioRespuesta.Desde(registro.Valor))
                : Resultado<RegistrarEnvioRespuesta>.Fallo(registro.Error);
        }
        catch (ConflictoDeEscrituraException)
        {
            return Resultado<RegistrarEnvioRespuesta>.Fallo(ErroresRegistroEnvio.VentaSimultanea);
        }
    }

    private async Task<HistorialCliente> ObtenerHistorialAsync(Persona persona, Ciudad ciudad,
        CancellationToken ct, HistorialCliente? remitente = null)
    {
        // Si la misma persona envía y recibe, su registro puede estar pendiente de guardar.
        var documento = new ClientePorDocumento(persona.TipoDocumento, persona.Documento);
        var cliente = remitente is not null && documento.IsSatisfiedBy(remitente.Cliente)
            ? remitente.Cliente
            : await clientes.SingleOrDefaultAsync(documento, ct) ?? new Cliente(persona.TipoDocumento, persona.Documento);

        var datos = new HistorialPorDatos(cliente, persona, ciudad);
        if (remitente is not null && datos.IsSatisfiedBy(remitente))
            return remitente;

        if (cliente.IdCliente != 0 && await historiales.FirstOrDefaultAsync(datos, ct) is { } anterior)
            return anterior;

        return new HistorialCliente(cliente, persona.PrimerNombre, persona.SegundoNombre, persona.PrimerApellido,
            persona.SegundoApellido, persona.Telefono, ciudad, persona.Direccion);
    }
}

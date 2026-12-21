using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;
using MediatR;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente;

public sealed record ConsultarClienteConsulta(string TipoDocumento, string Documento)
    : IRequest<Resultado<ConsultarClienteRespuesta>>;

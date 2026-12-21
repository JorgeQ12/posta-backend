using DOTNET_Admision_Envios.Aplicacion.Comunes.Modelos;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Clientes.Consultas.ConsultarCliente.Errores;

internal static class ErroresConsultaCliente
{
    public static Error ClienteNoEncontrado => new(TipoError.NoEncontrado, "Cliente no encontrado",
        "No hay envíos con este documento. Completa los datos del cliente para continuar.");
}

using Ardalis.Specification;
using DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Comunes.Dtos;
using DOTNET_Tarifas_Envios.Dominio.Modulos.Tarifas.Modelos.Tarifas;

namespace DOTNET_Tarifas_Envios.Aplicacion.Modulos.Tarifas.Especificaciones.Tarifas;

public sealed class RecargosInicialesEspecificacion : Specification<Recargo, IdentificadorRecargoDto>
{
    public RecargosInicialesEspecificacion(int idTarifa, int[] idsReservados)
    {
        Query.Where(r => r.IdTarifa == idTarifa || idsReservados.Contains(r.IdRecargo));
        Query.Select(r => new IdentificadorRecargoDto(r.IdRecargo, r.IdTarifa, r.Desde));
    }
}

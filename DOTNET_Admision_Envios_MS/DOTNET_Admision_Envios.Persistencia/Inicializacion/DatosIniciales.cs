using System.Data;
using DOTNET_Admision_Envios.Dominio.Comunes.Contratos;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Ciudades;
using DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.Especificaciones.Envios;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Clientes;
using DOTNET_Admision_Envios.Dominio.Modulos.Admision.Modelos.Envios;

namespace DOTNET_Admision_Envios.Persistencia.Inicializacion;

public sealed class DatosIniciales(IRepositorioEscritura<Ciudad> ciudades,
    IRepositorioEscritura<Consecutivo> consecutivos, IUnidadDeTrabajo unidad)
{
    private static readonly (string Codigo, string Nombre)[] Capitales =
    [
        ("05001", "Medellín"), ("08001", "Barranquilla"), ("11001", "Bogotá"), ("13001", "Cartagena"),
        ("15001", "Tunja"), ("17001", "Manizales"), ("18001", "Florencia"), ("19001", "Popayán"),
        ("20001", "Valledupar"), ("23001", "Montería"), ("27001", "Quibdó"), ("41001", "Neiva"),
        ("44001", "Riohacha"), ("47001", "Santa Marta"), ("50001", "Villavicencio"), ("52001", "Pasto"),
        ("54001", "Cúcuta"), ("63001", "Armenia"), ("66001", "Pereira"), ("68001", "Bucaramanga"),
        ("70001", "Sincelejo"), ("73001", "Ibagué"), ("76001", "Cali"), ("81001", "Arauca"),
        ("85001", "Yopal"), ("86001", "Mocoa"), ("88001", "San Andrés"), ("91001", "Leticia"),
        ("94001", "Inírida"), ("95001", "San José del Guaviare"), ("97001", "Mitú"), ("99001", "Puerto Carreño")
    ];

    public Task<int> InsertarFaltantesAsync(CancellationToken ct = default) =>
        unidad.EjecutarAsync(async cancelacion =>
        {
            var existentes = await ciudades.ListAsync(new CodigosDeCiudad(), cancelacion);
            var codigos = existentes.ToHashSet();
            var agregados = 0;
            foreach (var (codigo, nombre) in Capitales)
            {
                if (codigos.Contains(codigo)) continue;
                ciudades.Agregar(new Ciudad(codigo, nombre));
                agregados++;
            }

            if (!await consecutivos.AnyAsync(new ConsecutivoDeGuia(), cancelacion))
            {
                consecutivos.Agregar(Consecutivo.ParaGuias());
                agregados++;
            }

            return agregados;
        }, ct, IsolationLevel.Serializable);
}

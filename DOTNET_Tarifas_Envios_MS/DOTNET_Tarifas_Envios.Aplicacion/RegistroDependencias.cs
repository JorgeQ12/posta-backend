using DOTNET_Tarifas_Envios.Aplicacion.Comunes.Comportamientos;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Tarifas_Envios.Aplicacion;

public static class RegistroDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection servicios)
    {
        var aplicacion = typeof(RegistroDependencias).Assembly;
        servicios.AddValidatorsFromAssembly(aplicacion);
        servicios.AddMediatR(opciones =>
        {
            opciones.RegisterServicesFromAssembly(aplicacion);
            opciones.AddOpenBehavior(typeof(ComportamientoValidacion<,>));
        });
        return servicios;
    }
}

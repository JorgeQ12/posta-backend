using DOTNET_Admision_Envios.Aplicacion.Comunes.Comportamientos;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Aplicacion;

public static class RegistroDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection servicios)
    {
        servicios.AddValidatorsFromAssembly(typeof(RegistroDependencias).Assembly);
        servicios.AddMediatR(opciones =>
        {
            opciones.RegisterServicesFromAssembly(typeof(RegistroDependencias).Assembly);
            opciones.AddOpenBehavior(typeof(ComportamientoValidacion<,>));
        });
        return servicios;
    }
}

using DOTNET_Admision_Envios.Aplicacion.Comunes.Comportamientos;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DOTNET_Admision_Envios.Aplicacion;

public static class RegistroDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection servicios)
    {
        var ensamblado = typeof(RegistroDependencias).Assembly;
        servicios.AddValidatorsFromAssembly(ensamblado);
        servicios.AddMediatR(opciones =>
        {
            opciones.RegisterServicesFromAssembly(ensamblado);
            opciones.AddOpenBehavior(typeof(ComportamientoValidacion<,>));
        });
        return servicios;
    }
}

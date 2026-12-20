using DOTNET_Admision_Envios.Dominio.Modulos.Admision.ObjetosDeValor.Envios;

namespace DOTNET_Admision_Envios.Aplicacion.Modulos.Admision.CasosDeUso.Envios.Comunes.Dtos;

public sealed record DatosPaquete(decimal Peso, decimal Largo, decimal Ancho, decimal Alto, decimal ValorDeclarado)
{
    public Paquete CrearPaquete() => new(Peso, Largo, Ancho, Alto, ValorDeclarado);
}

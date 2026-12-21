FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /codigo
COPY . .
RUN dotnet publish DOTNET_Admision_Envios.Api/DOTNET_Admision_Envios.Api.csproj -c Release -o /salida --nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=compilacion /salida .
USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["dotnet", "DOTNET_Admision_Envios.Api.dll", "--ArchivoPrivado", "/etc/secrets/appsettings.Local.json"]

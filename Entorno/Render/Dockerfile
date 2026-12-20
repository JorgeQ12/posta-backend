FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
ARG PROYECTO
WORKDIR /codigo
COPY ${PROYECTO}_MS/ ./
RUN dotnet publish "${PROYECTO}.Api/${PROYECTO}.Api.csproj" -c Release -o /salida --nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends postgresql-client \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=compilacion /salida ./
COPY Entorno/Inicializar.sql Entorno/Render/iniciar.sh ./
RUN sed -i 's/\r$//' iniciar.sh Inicializar.sql
ARG PROYECTO
ENV PROYECTO=$PROYECTO ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["bash", "/app/iniciar.sh"]

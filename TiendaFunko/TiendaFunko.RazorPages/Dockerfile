FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copiar toda la carpeta de la solución para evitar errores de rutas o archivos faltantes
COPY TiendaFunko/ ./TiendaFunko/

RUN dotnet restore "TiendaFunko/TiendaFunko.Api/TiendaFunko.Api.csproj"

WORKDIR "/src/TiendaFunko/TiendaFunko.Api"
RUN dotnet publish "./TiendaFunko.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TiendaFunko.Api.dll"]
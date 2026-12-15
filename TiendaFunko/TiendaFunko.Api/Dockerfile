FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copiar archivos de gestión centralizada de paquetes y proyectos
COPY Directory.Build.props Directory.Packages.props ./
COPY TiendaFunko.Shared/TiendaFunko.Shared.csproj TiendaFunko.Shared/
COPY TiendaFunko.Api/TiendaFunko.Api.csproj TiendaFunko.Api/
RUN dotnet restore "TiendaFunko.Api/TiendaFunko.Api.csproj"

# Copiar el resto del código y publicar
COPY . .
WORKDIR "/src/TiendaFunko.Api"
RUN dotnet publish "./TiendaFunko.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
# CORREGIDO: --from=build en lugar de --from=publish
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TiendaFunko.Api.dll"]
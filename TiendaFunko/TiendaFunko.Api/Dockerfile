FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copiar primero los archivos de proyecto para aprovechar la caché de restore
COPY Directory.Build.props Directory.Packages.props ./
COPY TiendaFunko.Shared/TiendaFunko.Shared.csproj TiendaFunko.Shared/
COPY TiendaFunko.Api/TiendaFunko.Api.csproj TiendaFunko.Api/
RUN dotnet restore "TiendaFunko.Api/TiendaFunko.Api.csproj"

COPY . .
WORKDIR "/src/TiendaFunko.Api"
RUN dotnet publish "./TiendaFunko.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TiendaFunko.Api.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY TiendaFunko.Shared/TiendaFunko.Shared.csproj TiendaFunko.Shared/
COPY TiendaFunko.RazorPages/TiendaFunko.RazorPages.csproj TiendaFunko.RazorPages/
RUN dotnet restore "TiendaFunko.RazorPages/TiendaFunko.RazorPages.csproj"

COPY . .
WORKDIR "/src/TiendaFunko.RazorPages"
RUN dotnet publish "./TiendaFunko.RazorPages.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TiendaFunko.RazorPages.dll"]
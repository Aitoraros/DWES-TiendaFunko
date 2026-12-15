FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS base
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 ca-certificates && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /app/wwwroot/images/funkos && chown -R $APP_UID:$APP_UID /app
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY TiendaFunko/ ./TiendaFunko/

RUN dotnet restore "TiendaFunko/TiendaFunko.RazorPages/TiendaFunko.RazorPages.csproj"

WORKDIR "/src/TiendaFunko/TiendaFunko.RazorPages"
RUN dotnet publish "./TiendaFunko.RazorPages.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .
ENTRYPOINT ["dotnet", "TiendaFunko.RazorPages.dll"]
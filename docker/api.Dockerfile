FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero los archivos de proyecto: la restauración se reutiliza mientras no cambien.
COPY backend/global.json backend/Directory.Build.props backend/Directory.Packages.props ./
COPY backend/src/Catalog.Domain/Catalog.Domain.csproj src/Catalog.Domain/
COPY backend/src/Catalog.Application/Catalog.Application.csproj src/Catalog.Application/
COPY backend/src/Catalog.Infrastructure/Catalog.Infrastructure.csproj src/Catalog.Infrastructure/
COPY backend/src/Catalog.Api/Catalog.Api.csproj src/Catalog.Api/
RUN dotnet restore src/Catalog.Api/Catalog.Api.csproj

COPY .editorconfig ./
COPY backend/src/ src/
RUN dotnet publish src/Catalog.Api/Catalog.Api.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# El volumen de importaciones toma el dueño de esta carpeta al crearse.
RUN mkdir -p /var/lib/catalog/imports && chown $APP_UID /var/lib/catalog/imports
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Catalog.Api.dll"]

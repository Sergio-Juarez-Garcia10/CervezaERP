# syntax=docker/dockerfile:1
# Imagen única: la API de .NET sirviendo también la aplicación web (React) ya compilada.
# Se construye desde la raíz del repositorio:  docker build -f deploy/Dockerfile .

# ---------- 1) Compilar el frontend ----------
FROM node:22-alpine AS web
WORKDIR /web
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# ---------- 2) Compilar y publicar la API ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
# Primero solo los .csproj: así la restauración de paquetes se guarda en caché mientras no cambien las dependencias.
COPY src/Cerveza.Domain/Cerveza.Domain.csproj src/Cerveza.Domain/
COPY src/Cerveza.Application/Cerveza.Application.csproj src/Cerveza.Application/
COPY src/Cerveza.Infrastructure/Cerveza.Infrastructure.csproj src/Cerveza.Infrastructure/
COPY src/Cerveza.Api/Cerveza.Api.csproj src/Cerveza.Api/
RUN dotnet restore src/Cerveza.Api/Cerveza.Api.csproj
COPY src/ src/
RUN dotnet publish src/Cerveza.Api/Cerveza.Api.csproj -c Release -o /app --no-restore

# ---------- 3) Imagen final ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# curl: para el chequeo de salud. tzdata: zonas horarias (los reportes se calculan por día local del negocio).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl tzdata \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app ./
COPY --from=web /web/dist ./wwwroot

# Carpeta de las llaves de la cookie de sesión (se monta como volumen para que no se pierdan al actualizar).
RUN mkdir -p /var/keys && chown $APP_UID:$APP_UID /var/keys

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
EXPOSE 8080

# No se ejecuta como root.
USER $APP_UID
ENTRYPOINT ["dotnet", "Cerveza.Api.dll"]

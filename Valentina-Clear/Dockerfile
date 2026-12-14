# ---- Build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaurar primero (capa cacheada mientras no cambie el csproj)
COPY Valentina-Clear/Valentina-Clear.csproj Valentina-Clear/
RUN dotnet restore Valentina-Clear/Valentina-Clear.csproj

COPY Valentina-Clear/ Valentina-Clear/
RUN dotnet publish Valentina-Clear/Valentina-Clear.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

# Carpeta para las claves de Data Protection (se monta como volumen)
RUN mkdir -p /keys && chown $APP_UID /keys

# Usuario sin privilegios que ya trae la imagen oficial
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "Valentina-Clear.dll"]

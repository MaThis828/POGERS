# Build-Kontext ist das Repo-Wurzelverzeichnis (siehe docker-compose.yml)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Erst nur die Projektdateien, damit "restore" im Cache bleibt, solange sich keine Pakete aendern
COPY Pogers.Core/Pogers.Core.csproj Pogers.Core/
COPY Pogers.Infrastructure/Pogers.Infrastructure.csproj Pogers.Infrastructure/
COPY Pogers.Api/Pogers.Api.csproj Pogers.Api/
RUN dotnet restore Pogers.Api/Pogers.Api.csproj

COPY Pogers.Core/ Pogers.Core/
COPY Pogers.Infrastructure/ Pogers.Infrastructure/
COPY Pogers.Api/ Pogers.Api/
RUN dotnet publish Pogers.Api/Pogers.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# Das Volume uebernimmt beim ersten Start Besitzer und Rechte dieses Ordners
RUN mkdir /data && chown $APP_UID /data
COPY --from=build /app .
USER $APP_UID

ENV Urls=http://+:8080 \
    ConnectionStrings__Default="Data Source=/data/pogers.db"
EXPOSE 8080
ENTRYPOINT ["dotnet", "Pogers.Api.dll"]

# Build-Kontext ist das Repo-Wurzelverzeichnis (siehe docker-compose.yml)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Pogers.Core/Pogers.Core.csproj Pogers.Core/
COPY Pogers.Infrastructure/Pogers.Infrastructure.csproj Pogers.Infrastructure/
COPY Pogers.Worker/Pogers.Worker.csproj Pogers.Worker/
RUN dotnet restore Pogers.Worker/Pogers.Worker.csproj

COPY Pogers.Core/ Pogers.Core/
COPY Pogers.Infrastructure/ Pogers.Infrastructure/
COPY Pogers.Worker/ Pogers.Worker/
RUN dotnet publish Pogers.Worker/Pogers.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app

RUN mkdir /data && chown $APP_UID /data
COPY --from=build /app .
USER $APP_UID

# DipApi__ApiKey und Zeitplan__Uhrzeit kommen aus docker-compose.yml bzw. .env
ENV ConnectionStrings__Default="Data Source=/data/pogers.db"
ENTRYPOINT ["dotnet", "Pogers.Worker.dll"]

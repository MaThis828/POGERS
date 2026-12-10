# POGERS

[![CI](https://github.com/MaThis828/POGERS/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/MaThis828/POGERS/actions/workflows/ci.yml)
[![CodeQL](https://github.com/MaThis828/POGERS/actions/workflows/codeql.yml/badge.svg?branch=main)](https://github.com/MaThis828/POGERS/actions/workflows/codeql.yml)
[![Security](https://github.com/MaThis828/POGERS/actions/workflows/security.yml/badge.svg?branch=main)](https://github.com/MaThis828/POGERS/actions/workflows/security.yml)

Ein Webservice, der die Transparenz der deutschen Politiklandschaft erhöht.

Namentliche Abstimmungen des Bundestags mit dem Stimmverhalten jeder und jedes Abgeordneten, verknüpft
mit den Vorgängen der DIP. Daten von der [DIP-API](https://dip.bundestag.de/über-dip/hilfe/api) und
von [abgeordnetenwatch.de](https://www.abgeordnetenwatch.de/api) (CC0).

## Aufbau

| Projekt | Aufgabe |
|---------|---------|
| `Pogers.Core` | Entities, Matching, Schnittstellen. Ohne Pakete |
| `Pogers.Infrastructure` | EF Core (SQLite), API-Clients, Importdienste |
| `Pogers.Worker` | Migriert die DB und importiert aus DIP und abgeordnetenwatch. Fragt als einziger externe Quellen an |
| `Pogers.Api` | Liest die DB, REST für das Frontend |
| `Pogers.Tests` | xUnit |
| `web/` | Angular-Frontend |

## Voraussetzungen

- .NET 8 SDK
- Node.js mit npm (für `web/`)
- Ein API-Key für die DIP ([hier beantragen](https://dip.bundestag.de/über-dip/hilfe/api)), nur für den Worker

## Lokal starten

```bash
# einmalig: DIP-Key hinterlegen, nie in appsettings.json oder ins Repo
dotnet user-secrets set "DipApi:ApiKey" "<key>" --project Pogers.Worker

# Daten holen: legt ./pogers.db an bzw. aktualisiert sie und beendet sich
dotnet run --project Pogers.Worker

# Api: http://localhost:5080/swagger
dotnet run --project Pogers.Api

# Frontend: http://localhost:4200, /api geht per Proxy an die Api
cd web && npm install && npm start
```

- Ist `pogers.db` schon gefüllt, reichen Api und Frontend. Den Worker nur für neue Daten starten.
- Der erste Lauf auf einer leeren DB dauert etwa 10 Minuten. Danach holt der Worker nur noch Änderungen
  und braucht etwa eine Minute.
- Nach einer neuen Migration zuerst den Worker starten, denn nur er migriert.

## Tests

```bash
dotnet test
cd web && npm test -- --watch=false
```

## Qualitätssicherung

Bei jedem Pull Request und Push auf `main` laufen folgende Prüfungen:

| Workflow | Prüft |
|----------|-------|
| `CI` | Backend bauen und testen, Frontend bauen und per Vitest testen, Dependency Review |
| `CodeQL` | Statische Sicherheitsanalyse für C# und TypeScript |
| `Security` | Semgrep, Gitleaks (Secrets), NuGet-/npm-Abhängigkeiten |
| `Docker Compose` | Compose-Datei und Image-Build, ohne Deployment |

Ein Deployment ist bewusst nicht eingerichtet; der Betrieb bleibt lokal per Docker Compose.
Neue High-/Critical-Abhängigkeiten blockiert Dependency Review. Bestehende Findings werden
in den Audit-Artefakten berichtet.

## Betrieb

Docker-Setup mit täglichem Import: siehe [deploy/README.md](deploy/README.md).

Der Worker hält sich an Fair-Use-Regeln (mindestens 2 s zwischen Anfragen, 120 s Pause nach `429`) und
weicht keinem Bot-Schutz aus. Größere Abrufe bei abgeordnetenwatch bitte abends bzw. nachts.

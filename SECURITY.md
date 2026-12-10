# Sicherheit

## Unterstützte Version

Aktiv gepflegt wird der `main`-Branch. POGERS ist ein Schulprojekt und wird lokal betrieben.

## Sicherheitslücken melden

Bitte keine öffentlichen Issues für Sicherheitslücken anlegen. Nutze stattdessen
„Security“ → „Report a vulnerability“ im GitHub-Repository oder wende dich direkt
an das Projektteam.

## Umgang mit Secrets

- Der DIP-API-Key liegt ausschließlich in `dotnet user-secrets` oder in einer
  nicht versionierten `.env`-Datei.
- `.env`, `appsettings.*.local.json` und persönliche Schlüssel werden nie committet.
- In der CI laufen Secret-Scans (Gitleaks) und Dependency-Prüfungen.
- GitHub Secret Scanning und Push Protection sollten in den
  Repository-Einstellungen unter „Code security and analysis“ aktiviert sein.

Wenn versehentlich ein Secret committet wurde: sofort rotieren, nicht nur aus dem
letzten Commit entfernen. Die Git-Historie bleibt sonst lesbar.

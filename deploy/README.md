# POGERS betreiben (Docker)

Drei Container auf einem Server, eine gemeinsame SQLite-Datei:

```
Besucher ─► web (nginx + Angular, Port WEB_PORT) ─► /api ─► api (liest) ─┐
                                                                        ├─ Volume pogers-daten (/data/pogers.db)
          DIP-API, abgeordnetenwatch-API ◄── worker (schreibt) ─────┘
```

- **worker**: migriert die Datenbank und importiert täglich um `IMPORT_UHRZEIT`. Beim Start importiert
  er nur, wenn die DB leer ist oder seit dem letzten erfolgreichen Lauf ein Termin verpasst wurde
  (Tabelle `ImportLaeufe`). Ein Update mit `docker compose up` löst also keinen Lauf aus.
  Nur er fragt externe Quellen an, nur APIs: die DIP (Personen, Vorgänge) und abgeordnetenwatch
  (namentliche Abstimmungen, CC0). Besucher erzeugen keine Anfragen bei den Quellen.
- **api**: liest nur, ist von außen nicht erreichbar, nur über `web`.
- **web**: liefert Angular aus und leitet `/api` an die Api weiter.

## Erster Start

```bash
git clone <repo> pogers && cd pogers
cp .env.example .env        # DIP_API_KEY eintragen
docker compose up -d --build
docker compose logs -f worker
```

Der erste Lauf füllt die leere Datenbank. Wegen der Fair-Use-Drosselung (siehe unten) dauert er einige
Minuten, die Abstimmungen allein rund 4 Minuten. abgeordnetenwatch bittet, große Abfragen nachts zu
stellen (22 bis 6 Uhr): den ersten Start also möglichst abends machen oder `IMPORT_UHRZEIT` nachts lassen.
Bis die Migration durch ist (wenige Sekunden), kann die Api Fehler liefern.

## Aktualisieren

```bash
git pull
docker compose up -d --build
```

Neue Migrationen spielt der Worker beim Start ein. Einen Lauf sofort von Hand, z. B. nach einer
Änderung am Import (ohne Uhrzeit läuft der Worker einmal und beendet sich):

```bash
docker compose stop worker
docker compose run --rm -e Zeitplan__Uhrzeit= worker
docker compose start worker
```

Jeder Lauf holt aus der DIP nur die Vorgänge, die sich seit dem letzten erfolgreichen Lauf geändert
haben (einen Tag Überlappung). Gab es noch keinen, holt er alle.

## Backup

Nicht kopieren, während der Worker schreibt:

```bash
docker compose stop worker
docker compose cp worker:/data/pogers.db ./pogers-$(date +%F).db
docker compose start worker
```

## Fair Use gegenüber den Quellen

Gilt für alle Quellen. Die Regeln sind doppelt so vorsichtig wie die von abgeordnetenwatch, einstellbar
unter `Drosselung` in `Pogers.Worker/appsettings.json`:

| Regel | Wert |
|-------|------|
| Abstand zwischen zwei Anfragen an dieselbe Quelle | ≥ 2 s (also ≤ 15 pro Minute) |
| Warten nach `429 Too Many Requests` | 120 s, oder länger, wenn der Server es per `Retry-After` verlangt |
| Wiederholung nach 5xx/Timeout | ab 4 s, wachsend, höchstens 3-mal |
| Zeit je Versuch | DIP 30 s, abgeordnetenwatch 60 s (`VersuchSekunden` der Quelle) |
| Abstimmungsschritt gescheitert | ein zweiter Versuch nach 10 min (`Zeitplan:ZweiterVersuchMinuten`), nie beim Bot-Schutz |

Meldet der Worker „Bot-Schutz von bundestag.de“, wurde die IP gesperrt. Dann **nicht** erneut
starten, sondern frühestens am nächsten Tag.

## Wichtig

- Das Volume muss ein **lokales** Docker-Volume bleiben. SQLite auf Netzlaufwerken (NFS, SMB,
  Azure Files) führt zu Sperrproblemen und kaputten Dateien.
- `.env` enthält den API-Key und wird nicht committet.
- HTTPS macht ein Reverse Proxy vor `web` (z. B. Caddy) oder ein Tunnel (z. B. Cloudflare Tunnel).

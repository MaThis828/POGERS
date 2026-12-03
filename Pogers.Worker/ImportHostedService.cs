using System.Globalization;
using Pogers.Core.Services;
using Pogers.Core.Zeitplanung;
using Pogers.Infrastructure.Bundestag;

namespace Pogers.Worker
{
    /// <summary>
    /// Importiert Personen, Vorgaenge und Abstimmungen und verknuepft sie.
    /// Ohne Zeitplan:Uhrzeit einmal und danach Ende, sonst beim Start und dann taeglich.
    /// </summary>
    public class ImportHostedService : BackgroundService
    {
        private readonly IServiceProvider _dienste;
        private readonly IHostApplicationLifetime _lebenszyklus;
        private readonly IConfiguration _konfiguration;
        private readonly ILogger<ImportHostedService> _logger;

        public ImportHostedService(
            IServiceProvider dienste,
            IHostApplicationLifetime lebenszyklus,
            IConfiguration konfiguration,
            ILogger<ImportHostedService> logger)
        {
            _dienste = dienste;
            _lebenszyklus = lebenszyklus;
            _konfiguration = konfiguration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var uhrzeit = _konfiguration["Zeitplan:Uhrzeit"];
            if (string.IsNullOrWhiteSpace(uhrzeit))
            {
                if (!await LaufAsync(stoppingToken))
                    Environment.ExitCode = 1;
                _lebenszyklus.StopApplication();
                return;
            }

            var zeit = TimeOnly.Parse(uhrzeit, CultureInfo.InvariantCulture);
            var zone = TimeZoneInfo.FindSystemTimeZoneById(_konfiguration["Zeitplan:Zeitzone"] ?? "Europe/Berlin");

            while (!stoppingToken.IsCancellationRequested)
            {
                await LaufAsync(stoppingToken);

                var naechster = TaeglicherZeitplan.NaechsterLauf(DateTimeOffset.UtcNow, zeit, zone);
                _logger.LogInformation("Naechster Import {Zeitpunkt}.", naechster);
                try
                {
                    await Task.Delay(naechster - DateTimeOffset.UtcNow, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        /// <returns>false, wenn der Lauf mit einem Fehler endete</returns>
        private async Task<bool> LaufAsync(CancellationToken ct)
        {
            var wahlperiode = _konfiguration.GetValue("Wahlperiode", 21);

            try
            {
                using (var bereich = _dienste.CreateScope())
                {
                    var dienste = bereich.ServiceProvider;

                    await dienste.GetRequiredService<IPersonImportService>().ImportAsync(wahlperiode, ct);
                    await dienste.GetRequiredService<IVorgangImportService>().ImportAsync(wahlperiode, ct);
                }

                // Ohne neue Abstimmungen lassen sich die vorhandenen trotzdem verknuepfen
                var fehlerfrei = true;
                try
                {
                    await ImportiereAbstimmungenAsync(ct);
                }
                catch (Exception fehler) when (fehler is not OperationCanceledException)
                {
                    _logger.LogError(fehler, "Der Abstimmungsimport ist fehlgeschlagen.");
                    fehlerfrei = false;
                }

                using (var bereich = _dienste.CreateScope())
                    await bereich.ServiceProvider.GetRequiredService<IVorgangZuordnungService>().VerknuepfeAsync(wahlperiode, ct);

                return fehlerfrei;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                _logger.LogInformation("Import abgebrochen.");
                return true;
            }
            catch (Exception fehler)
            {
                _logger.LogError(fehler, "Der Import ist fehlgeschlagen.");
                return false;
            }
        }

        // Alle seit Beginn der Wahlperiode: fuellt eine leere Datenbank und holt nach einem Ausfall nach
        private async Task ImportiereAbstimmungenAsync(CancellationToken ct)
        {
            var beginn = DateOnly.Parse(_konfiguration["WahlperiodeBeginn"] ?? "2025-03-25", CultureInfo.InvariantCulture);
            var gelesen = 0;
            var neu = 0;

            using var listenBereich = _dienste.CreateScope();
            var liste = listenBereich.ServiceProvider.GetRequiredService<IAbstimmungsListeClient>();

            await foreach (var link in liste.GetAbstimmungenAsync(ct))
            {
                if (link.Datum < beginn)
                    break;
                gelesen++;

                // Eigener Scope je Abstimmung, damit ein Fehler nicht die anderen mitreisst
                using var bereich = _dienste.CreateScope();
                try
                {
                    if (await bereich.ServiceProvider.GetRequiredService<IAbstimmungImportService>().ImportAsync(link, ct))
                        neu++;
                }
                catch (Exception fehler) when (fehler is not OperationCanceledException)
                {
                    _logger.LogError(fehler, "Abstimmung {Url} fehlgeschlagen.", link.XlsxUrl);
                }
            }

            _logger.LogInformation("Abstimmungsimport seit {Beginn}: {Neu} von {Gelesen} neu.", beginn, neu, gelesen);
        }
    }
}

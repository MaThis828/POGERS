using System.Globalization;
using Pogers.Core.Services;
using Pogers.Core.Zeitplanung;
using Pogers.Infrastructure.Dip;

namespace Pogers.Worker
{
    /// <summary>
    /// Importiert Personen, Vorgaenge und Abstimmungen und verknuepft sie.
    /// Ohne Zeitplan:Uhrzeit einmal und danach Ende, sonst taeglich. Beim Start nur, wenn ein Termin verpasst wurde.
    /// </summary>
    public class ImportHostedService : BackgroundService
    {
        // Die DIP setzt "aktualisiert" teils erst Stunden spaeter sichtbar, darum ueberlappen die Laeufe
        private static readonly TimeSpan Puffer = TimeSpan.FromDays(1);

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

        private int Wahlperiode => _konfiguration.GetValue("Wahlperiode", 21);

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

            DateTimeOffset? letzterErfolg;
            using (var bereich = _dienste.CreateScope())
                letzterErfolg = await bereich.ServiceProvider.GetRequiredService<IImportLaufService>().LetzterErfolgAsync(Wahlperiode, stoppingToken);

            if (TaeglicherZeitplan.ImportFaellig(letzterErfolg, DateTimeOffset.UtcNow, zeit, zone))
                await LaufAsync(stoppingToken);
            else
                _logger.LogInformation("Kein Import beim Start, der letzte erfolgreiche begann {Zeitpunkt}.", letzterErfolg);

            while (!stoppingToken.IsCancellationRequested)
            {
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

                await LaufAsync(stoppingToken);
            }
        }

        /// <returns>false, wenn der Lauf mit einem Fehler endete</returns>
        private async Task<bool> LaufAsync(CancellationToken ct)
        {
            var wahlperiode = Wahlperiode;
            int laufId;
            DateTimeOffset? letzterErfolg;
            using (var bereich = _dienste.CreateScope())
            {
                var laeufe = bereich.ServiceProvider.GetRequiredService<IImportLaufService>();
                letzterErfolg = await laeufe.LetzterErfolgAsync(wahlperiode, ct);
                laufId = await laeufe.BeginneAsync(wahlperiode, ct);
            }

            var fehlerfrei = false;
            try
            {
                using (var bereich = _dienste.CreateScope())
                {
                    var dienste = bereich.ServiceProvider;

                    await dienste.GetRequiredService<IPersonImportService>().ImportAsync(wahlperiode, ct);
                    await dienste.GetRequiredService<IVorgangImportService>().ImportAsync(wahlperiode, letzterErfolg - Puffer, ct);
                }

                // Ohne neue Abstimmungen lassen sich die vorhandenen trotzdem verknuepfen
                fehlerfrei = true;
                try
                {
                    var pause = TimeSpan.FromMinutes(_konfiguration.GetValue("Zeitplan:ZweiterVersuchMinuten", 10.0));
                    await Wiederholung.MitZweitemVersuchAsync(async versuchCt =>
                        {
                            using var bereich = _dienste.CreateScope();
                            await bereich.ServiceProvider.GetRequiredService<IAbstimmungImportService>().ImportAsync(wahlperiode, versuchCt);
                        },
                        pause,
                        fehler => fehler is not DipApiException,
                        fehler => _logger.LogWarning(fehler, "Der Abstimmungsimport ist fehlgeschlagen, zweiter Versuch in {Pause}.", pause),
                        ct);
                }
                catch (Exception fehler) when (fehler is not OperationCanceledException)
                {
                    _logger.LogError(fehler, "Der Abstimmungsimport ist auch im zweiten Versuch fehlgeschlagen.");
                    fehlerfrei = false;
                }

                using (var bereich = _dienste.CreateScope())
                    await bereich.ServiceProvider.GetRequiredService<IVorgangZuordnungService>().VerknuepfeAsync(wahlperiode, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                _logger.LogInformation("Import abgebrochen.");
                fehlerfrei = false;
                await BeendeAsync(laufId, fehlerfrei);
                return true;
            }
            catch (Exception fehler)
            {
                _logger.LogError(fehler, "Der Import ist fehlgeschlagen.");
                fehlerfrei = false;
            }

            await BeendeAsync(laufId, fehlerfrei);
            return fehlerfrei;
        }

        // Ohne Token, damit auch ein abgebrochener Lauf sein Ende vermerkt
        private async Task BeendeAsync(int laufId, bool erfolgreich)
        {
            try
            {
                using var bereich = _dienste.CreateScope();
                await bereich.ServiceProvider.GetRequiredService<IImportLaufService>().BeendeAsync(laufId, erfolgreich, CancellationToken.None);
            }
            catch (Exception fehler)
            {
                _logger.LogError(fehler, "Das Ende des Laufs {Id} liess sich nicht vermerken.", laufId);
            }
        }
    }
}

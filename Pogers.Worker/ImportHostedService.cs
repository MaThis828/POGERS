using Pogers.Core.Services;
using Pogers.Infrastructure.Bundestag;

namespace Pogers.Worker
{
    /// <summary>
    /// Importiert einmal beim Start Personen, Vorgaenge und die neuesten Abstimmungen, verknuepft sie und beendet danach den Host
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
            var wahlperiode = _konfiguration.GetValue("Wahlperiode", 21);

            try
            {
                using (var bereich = _dienste.CreateScope())
                {
                    var dienste = bereich.ServiceProvider;

                    await dienste.GetRequiredService<IPersonImportService>().ImportAsync(wahlperiode, stoppingToken);
                    await dienste.GetRequiredService<IVorgangImportService>().ImportAsync(wahlperiode, stoppingToken);
                }

                await ImportiereAbstimmungenAsync(stoppingToken);

                using (var bereich = _dienste.CreateScope())
                    await bereich.ServiceProvider.GetRequiredService<IVorgangZuordnungService>().VerknuepfeAsync(wahlperiode, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Import abgebrochen.");
            }
            catch (Exception fehler)
            {
                _logger.LogError(fehler, "Der Import ist fehlgeschlagen.");
                Environment.ExitCode = 1;
            }
            finally
            {
                _lebenszyklus.StopApplication();
            }
        }

        private async Task ImportiereAbstimmungenAsync(CancellationToken ct)
        {
            var anzahl = _konfiguration.GetValue("AbstimmungenJeLauf", 30);
            var gelesen = 0;
            var neu = 0;

            using var listenBereich = _dienste.CreateScope();
            var liste = listenBereich.ServiceProvider.GetRequiredService<IAbstimmungsListeClient>();

            await foreach (var link in liste.GetAbstimmungenAsync(ct))
            {
                if (++gelesen > anzahl)
                    break;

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

            _logger.LogInformation("Abstimmungsimport: {Neu} von {Anzahl} neu.", neu, anzahl);
        }
    }
}

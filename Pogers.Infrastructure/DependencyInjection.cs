using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pogers.Core.Services;
using Pogers.Infrastructure.Abgeordnetenwatch;
using Pogers.Infrastructure.Dip;
using Pogers.Infrastructure.Http;
using Pogers.Infrastructure.Services;

namespace Pogers.Infrastructure
{
    /// <summary>
    /// Registrierungen der Infrastruktur. Jeder Host setzt sich zusammen, was er braucht.
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Datenbankzugriff. Brauchen Worker und Api.
        /// </summary>
        public static IServiceCollection AddPersistence(
            this IServiceCollection dienste, IConfiguration konfiguration)
        {
            dienste.AddDbContext<PogersDbContext>(o =>
                o.UseSqlite(konfiguration.GetConnectionString("Default")));

            return dienste;
        }

        /// <summary>
        /// Lesende Abfragen fuer die Api
        /// </summary>
        public static IServiceCollection AddAbfragen(this IServiceCollection dienste)
        {
            dienste.AddScoped<IPersonQueryService, PersonQueryService>();
            dienste.AddScoped<IAbstimmungQueryService, AbstimmungQueryService>();
            dienste.AddScoped<IStatusQueryService, StatusQueryService>();

            return dienste;
        }

        /// <summary>
        /// Import aus DIP und abgeordnetenwatch. Braucht nur der Worker, darum prueft nur er den Key.
        /// </summary>
        public static IServiceCollection AddImport(
            this IServiceCollection dienste, IConfiguration konfiguration)
        {
            dienste.AddOptions<DipApiOptions>()
                .Bind(konfiguration.GetSection("DipApi"))
                .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                    "DipApi:ApiKey fehlt. Setzen mit: " +
                    "dotnet user-secrets set \"DipApi:ApiKey\" \"<key>\" --project Pogers.Worker")
                .ValidateOnStart();

            var drosselung = konfiguration.GetSection("Drosselung").Get<DrosselungOptions>() ?? new DrosselungOptions();

            var dip = konfiguration.GetSection("DipApi").Get<DipApiOptions>() ?? new DipApiOptions();
            var aw = konfiguration.GetSection("Abgeordnetenwatch").Get<AbgeordnetenwatchOptions>() ?? new AbgeordnetenwatchOptions();

            dienste.AddSingleton(TimeProvider.System);
            dienste.AddScoped<IImportLaufService, ImportLaufService>();

            dienste.AddHttpClient<IDipApiClient, DipApiClient>().MitFairUse(drosselung, dip.VersuchSekunden);
            dienste.AddScoped<IPersonImportService, PersonImportService>();
            dienste.AddScoped<IVorgangImportService, VorgangImportService>();

            dienste.AddOptions<AbgeordnetenwatchOptions>().Bind(konfiguration.GetSection("Abgeordnetenwatch"));
            dienste.AddHttpClient<IAbgeordnetenwatchClient, AbgeordnetenwatchClient>().MitFairUse(drosselung, aw.VersuchSekunden);
            dienste.AddScoped<IAbstimmungImportService, AbstimmungImportService>();
            dienste.AddScoped<IVorgangZuordnungService, VorgangZuordnungService>();

            return dienste;
        }

        // Wiederholt 5xx, 408, 429 und Zeitueberschreitungen. Die Drosselung sitzt innen,
        // damit auch jede Wiederholung den Mindestabstand einhaelt.
        private static IHttpClientBuilder MitFairUse(this IHttpClientBuilder client, DrosselungOptions regeln, double versuchSekunden)
        {
            var bei429 = TimeSpan.FromSeconds(regeln.WartezeitBei429Sekunden);
            var versuch = TimeSpan.FromSeconds(versuchSekunden);

            // Die Gesamtzeit regeln die Wiederholungen, nicht das Standard-Timeout von 100 s
            client.ConfigureHttpClient(http => http.Timeout = Timeout.InfiniteTimeSpan);

            client.AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = versuch;
                o.CircuitBreaker.SamplingDuration = 2 * versuch;
                o.Retry.Delay = TimeSpan.FromSeconds(regeln.WiederholungSekunden);
                o.Retry.DelayGenerator = argumente => ValueTask.FromResult(Wartezeiten.Bei429(argumente.Outcome.Result, bei429));
                o.TotalRequestTimeout.Timeout = (o.Retry.MaxRetryAttempts + 1) * versuch + o.Retry.MaxRetryAttempts * bei429;
            });

            var takt = new Taktgeber(TimeSpan.FromSeconds(regeln.AbstandSekunden));
            client.AddHttpMessageHandler(() => new DrosselHandler(takt));

            return client;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pogers.Core.Services;
using Pogers.Infrastructure.Bundestag;
using Pogers.Infrastructure.Dip;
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

            return dienste;
        }

        /// <summary>
        /// Import aus der DIP-API. Braucht nur der Worker, darum prueft nur er den Key.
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

            dienste.AddHttpClient<IDipApiClient, DipApiClient>().MitWiederholungen();
            dienste.AddScoped<IPersonImportService, PersonImportService>();
            dienste.AddScoped<IVorgangImportService, VorgangImportService>();

            dienste.AddHttpClient<IAbstimmungsListeClient, AbstimmungsListeClient>().MitWiederholungen();
            dienste.AddScoped<IAbstimmungImportService, AbstimmungImportService>();
            dienste.AddScoped<IVorgangZuordnungService, VorgangZuordnungService>();

            return dienste;
        }

        // Wiederholt 5xx, 408, 429 und Zeitueberschreitungen mit wachsendem Abstand.
        // Die DIP braucht fuer grosse Seiten laenger als die Standard-10-Sekunden je Versuch.
        private static IHttpClientBuilder MitWiederholungen(this IHttpClientBuilder client)
        {
            client.AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(90);
            });
            return client;
        }
    }
}

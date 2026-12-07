using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pogers.Core.Services;
using Pogers.Infrastructure;
using Pogers.Infrastructure.Abgeordnetenwatch;
using Pogers.Infrastructure.Dip;

namespace Pogers.Tests
{
    /// <summary>
    /// Baut den ServiceProvider mit voller Validierung, damit Lebensdauer-Fehler
    /// hier auffallen und nicht erst zur Laufzeit.
    /// </summary>
    public class DependencyInjectionTests
    {
        private static IConfiguration Konfiguration(string? apiKey = "testkey")
        {
            var werte = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Data Source=:memory:",
                ["DipApi:BaseUrl"] = "https://dip.test/api/v1",
                ["Drosselung:AbstandSekunden"] = "0",
                ["Drosselung:WiederholungSekunden"] = "0.01",
                ["Drosselung:WartezeitBei429Sekunden"] = "0.3"
            };
            if (apiKey is not null)
                werte["DipApi:ApiKey"] = apiKey;

            return new ConfigurationBuilder().AddInMemoryCollection(werte).Build();
        }

        private static ServiceProvider Baue(Action<IServiceCollection> registrieren)
        {
            var dienste = new ServiceCollection();
            dienste.AddLogging();
            registrieren(dienste);

            return dienste.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });
        }

        [Fact]
        public void AddPersistence_registriert_den_DbContext()
        {
            using var anbieter = Baue(d => d.AddPersistence(Konfiguration()));

            using var bereich = anbieter.CreateScope();
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<PogersDbContext>());
        }

        [Fact]
        public void AddAbfragen_registriert_die_Personenabfrage()
        {
            using var anbieter = Baue(d => d.AddPersistence(Konfiguration(apiKey: null)).AddAbfragen());

            using var bereich = anbieter.CreateScope();
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IPersonQueryService>());
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IAbstimmungQueryService>());
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IStatusQueryService>());
        }

        [Fact]
        public void AddImport_registriert_den_Personenimport()
        {
            var konfiguration = Konfiguration();
            using var anbieter = Baue(d => d.AddPersistence(konfiguration).AddImport(konfiguration));

            using var bereich = anbieter.CreateScope();
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IPersonImportService>());
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IVorgangImportService>());
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IAbstimmungImportService>());
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IVorgangZuordnungService>());
            Assert.NotNull(bereich.ServiceProvider.GetRequiredService<IImportLaufService>());
            Assert.Equal("https://dip.test/api/v1",
                anbieter.GetRequiredService<IOptions<DipApiOptions>>().Value.BaseUrl);
        }

        [Fact]
        public async Task AddImport_wiederholt_voruebergehende_Fehler_der_DIP()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWith(HttpStatusCode.ServiceUnavailable)
                .RespondWithJson(TestFactory.Seite(null, TestFactory.Person(1, "Olaf", "Scholz")));
            var konfiguration = Konfiguration();
            using var anbieter = Baue(d =>
            {
                d.AddPersistence(konfiguration).AddImport(konfiguration);
                d.AddHttpClient<IDipApiClient, DipApiClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
            });

            var personen = await anbieter.GetRequiredService<IDipApiClient>().GetPersonenAsync(21).ToListAsync();

            Assert.Single(personen);
            Assert.Equal(2, handler.AngefragteUrls.Count);
        }

        [Fact]
        public async Task AddImport_wartet_nach_429_die_eingestellte_Zeit()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWith(HttpStatusCode.TooManyRequests)
                .RespondWithJson(TestFactory.Seite(null));
            var konfiguration = Konfiguration();
            using var anbieter = Baue(d =>
            {
                d.AddPersistence(konfiguration).AddImport(konfiguration);
                d.AddHttpClient<IDipApiClient, DipApiClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
            });

            var uhr = System.Diagnostics.Stopwatch.StartNew();
            await anbieter.GetRequiredService<IDipApiClient>().GetPersonenAsync(21).ToListAsync();

            Assert.Equal(2, handler.AngefragteUrls.Count);
            Assert.True(uhr.ElapsedMilliseconds >= 250, $"Nur {uhr.ElapsedMilliseconds} ms gewartet");
        }

        [Fact]
        public async Task AddImport_wartet_auch_bei_abgeordnetenwatch_nach_429()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWith(HttpStatusCode.TooManyRequests)
                .RespondWithJson(AwDaten.Seite());
            var konfiguration = Konfiguration();
            using var anbieter = Baue(d =>
            {
                d.AddPersistence(konfiguration).AddImport(konfiguration);
                d.AddHttpClient<IAbgeordnetenwatchClient, AbgeordnetenwatchClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
            });

            var uhr = System.Diagnostics.Stopwatch.StartNew();
            await anbieter.GetRequiredService<IAbgeordnetenwatchClient>().GetStimmenAsync(6783);

            Assert.Equal(2, handler.AngefragteUrls.Count);
            Assert.True(uhr.ElapsedMilliseconds >= 250, $"Nur {uhr.ElapsedMilliseconds} ms gewartet");
        }

        [Fact]
        public async Task AddImport_bricht_einen_haengenden_Versuch_bei_abgeordnetenwatch_nach_der_eingestellten_Zeit_ab()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJsonAfter(TimeSpan.FromSeconds(10), AwDaten.Seite())
                .RespondWithJson(AwDaten.Seite(AwDaten.Stimme(1, 70826, "yes")));
            var konfiguration = new ConfigurationBuilder()
                .AddConfiguration(Konfiguration())
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Abgeordnetenwatch:VersuchSekunden"] = "0.3" })
                .Build();
            using var anbieter = Baue(d =>
            {
                d.AddPersistence(konfiguration).AddImport(konfiguration);
                d.AddHttpClient<IAbgeordnetenwatchClient, AbgeordnetenwatchClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
            });

            var stimmen = await anbieter.GetRequiredService<IAbgeordnetenwatchClient>().GetStimmenAsync(6783);

            Assert.Single(stimmen);
            Assert.Equal(2, handler.AngefragteUrls.Count);
        }

        [Fact]
        public void Abgeordnetenwatch_bekommt_mehr_Zeit_je_Versuch_als_die_DIP()
        {
            Assert.Equal(60, new AbgeordnetenwatchOptions().VersuchSekunden);
            Assert.Equal(30, new DipApiOptions().VersuchSekunden);
        }

        [Fact]
        public void AddImport_ergaenzt_die_Perioden_von_abgeordnetenwatch_aus_der_Konfiguration()
        {
            var konfiguration = new ConfigurationBuilder()
                .AddConfiguration(Konfiguration())
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Abgeordnetenwatch:Perioden:22"] = "200" })
                .Build();
            using var anbieter = Baue(d => d.AddPersistence(konfiguration).AddImport(konfiguration));

            var perioden = anbieter.GetRequiredService<IOptions<AbgeordnetenwatchOptions>>().Value.Perioden;

            Assert.Equal((161, 200), (perioden[21], perioden[22]));
        }

        [Fact]
        public void AddImport_ohne_Key_meldet_wie_man_ihn_setzt()
        {
            var konfiguration = Konfiguration(apiKey: null);
            using var anbieter = Baue(d => d.AddPersistence(konfiguration).AddImport(konfiguration));

            var fehler = Assert.Throws<OptionsValidationException>(
                () => anbieter.GetRequiredService<IOptions<DipApiOptions>>().Value);

            Assert.Contains("user-secrets", fehler.Message);
        }
    }
}

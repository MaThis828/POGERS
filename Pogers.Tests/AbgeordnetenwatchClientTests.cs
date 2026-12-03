using Microsoft.Extensions.Options;
using Pogers.Infrastructure.Abgeordnetenwatch;

namespace Pogers.Tests
{
    public class AbgeordnetenwatchClientTests
    {
        [Fact]
        public async Task Liest_die_Abstimmungen_der_Wahlperiode()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(AwDaten.Seite(AwDaten.Abstimmung(6783, "Bundeshaushalt 2027")));

            var abstimmungen = await Client(handler).GetAbstimmungenAsync(21);

            var abstimmung = Assert.Single(abstimmungen);
            Assert.Equal((6783, "Bundeshaushalt 2027", new DateOnly(2026, 11, 27), true),
                (abstimmung.Id, abstimmung.Label, abstimmung.FieldPollDate, abstimmung.FieldAccepted));
            Assert.Equal(new[] { "Staat und Verwaltung" }, abstimmung.FieldTopics!.Select(t => t.Label));
            Assert.Contains("/polls?field_legislature=161&", handler.AngefragteUrls[0]);
        }

        [Fact]
        public async Task Unbekannte_Wahlperiode_ist_ein_Konfigurationsfehler()
        {
            var fehler = await Assert.ThrowsAsync<InvalidOperationException>(
                () => Client(new FakeHttpMessageHandler()).GetAbstimmungenAsync(22));

            Assert.Contains("Abgeordnetenwatch:Perioden", fehler.Message);
        }

        [Fact]
        public async Task Holt_weitere_Seiten_bis_alle_gelesen_sind()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(AwDaten.SeiteVon(2, AwDaten.Stimme(1, 70826, "yes")))
                .RespondWithJson(AwDaten.SeiteVon(2, AwDaten.Stimme(2, 72158, "no")));

            var stimmen = await Client(handler).GetStimmenAsync(6783);

            Assert.Equal(new[] { "yes", "no" }, stimmen.Select(s => s.Vote));
            Assert.Contains("range_start=1", handler.AngefragteUrls[1]);
        }

        [Fact]
        public async Task Liest_Stimmen_mit_Mandat_und_Fraktion()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(AwDaten.Seite(AwDaten.Stimme(1, 70826, "abstain", "SPD")));

            var stimme = Assert.Single(await Client(handler).GetStimmenAsync(6783));

            Assert.Equal((70826, "abstain", "SPD (Bundestag 2025 - 2029)"), (stimme.Mandate!.Id, stimme.Vote, stimme.Fraction!.Label));
            Assert.Contains("/votes?poll=6783&", handler.AngefragteUrls[0]);
        }

        [Fact]
        public async Task Fragt_Mandate_gebuendelt_nach_Id_ab()
        {
            var ids = Enumerable.Range(1, 150).ToList();
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(AwDaten.Seite(ids.Take(100).Select(id => AwDaten.Mandat(id, id, "SPD")).ToArray()))
                .RespondWithJson(AwDaten.Seite(ids.Skip(100).Select(id => AwDaten.Mandat(id, id, "AfD")).ToArray()));

            var mandate = await Client(handler).GetMandateAsync(ids);

            Assert.Equal(ids, mandate.Select(m => m.Id));
            Assert.Equal(2, handler.AngefragteUrls.Count);
            Assert.Contains("id[in]=[1,2,", Uri.UnescapeDataString(handler.AngefragteUrls[0]));
            Assert.Contains("[101,", Uri.UnescapeDataString(handler.AngefragteUrls[1]));
            Assert.Equal("SPD (Bundestag 2025 - 2029)", mandate[0].FractionMembership![0].Fraction.Label);
        }

        [Fact]
        public async Task Fragt_beendete_Mandate_einzeln_nach()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(AwDaten.Seite(AwDaten.Mandat(1, 11, "SPD")))
                .RespondWithJson($"{{\"data\": {AwDaten.Mandat(68757, 12, "BÜNDNIS 90/DIE GRÜNEN")}}}");

            var mandate = await Client(handler).GetMandateAsync(new[] { 1, 68757 });

            Assert.Equal(new[] { 1, 68757 }, mandate.Select(m => m.Id));
            Assert.EndsWith("/candidacies-mandates/68757", handler.AngefragteUrls[1]);
        }

        [Fact]
        public async Task Fragt_Politiker_gebuendelt_nach_Id_ab()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(AwDaten.Seite(AwDaten.Politiker(11, "Beatrix", "von Storch")));

            var politiker = Assert.Single(await Client(handler).GetPolitikerAsync(new[] { 11 }));

            Assert.Equal(("Beatrix", "von Storch"), (politiker.FirstName, politiker.LastName));
            Assert.Contains("/politicians?id[in]=[11]", Uri.UnescapeDataString(handler.AngefragteUrls[0]));
        }

        [Fact]
        public async Task Ohne_Ids_wird_nichts_angefragt()
        {
            var handler = new FakeHttpMessageHandler();

            Assert.Empty(await Client(handler).GetMandateAsync(Array.Empty<int>()));
            Assert.Empty(handler.AngefragteUrls);
        }

        private static AbgeordnetenwatchClient Client(FakeHttpMessageHandler handler) =>
            new(handler.CreateClient(), Options.Create(new AbgeordnetenwatchOptions { BaseUrl = "https://aw.test/api/v2" }));
    }
}

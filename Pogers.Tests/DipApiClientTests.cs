using System.Net;
using Pogers.Infrastructure.Dip;

namespace Pogers.Tests
{
    public class DipApiClientTests
    {
        [Fact]
        public async Task Liefert_Personen_ueber_mehrere_Cursor_Seiten()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(TestFactory.Seite("seite2", TestFactory.Person(1, "Lars", "Klingbeil")))
                .RespondWithJson(TestFactory.Seite("seite2", TestFactory.Person(2, "Olaf", "Scholz")));

            var personen = await TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync();

            Assert.Equal(new[] { "Klingbeil", "Scholz" }, personen.Select(p => p.Nachname));
            Assert.Contains("cursor=seite2", handler.AngefragteUrls[1]);
        }

        [Fact]
        public async Task Endet_bei_Cursor_null()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(TestFactory.Seite(null, TestFactory.Person(1, "Olaf", "Scholz")));

            var personen = await TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync();

            Assert.Single(personen);
            Assert.Single(handler.AngefragteUrls);
        }

        [Fact]
        public async Task Endet_bei_leerer_Seite()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(TestFactory.Seite("weiter", TestFactory.Person(1, "Olaf", "Scholz")))
                .RespondWithJson(TestFactory.Seite("nochweiter"));

            var personen = await TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync();

            Assert.Single(personen);
            Assert.Equal(2, handler.AngefragteUrls.Count);
        }

        [Fact]
        public async Task Wahlperiode_steht_in_der_Url_und_der_Key_nur_im_Header()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null));

            await TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync();

            Assert.Contains("f.wahlperiode=21", handler.AngefragteUrls[0]);
            Assert.DoesNotContain("testkey", handler.AngefragteUrls[0]);
            Assert.Equal("ApiKey testkey", handler.AuthorizationHeader[0]);
        }

        [Fact]
        public async Task Personensuche_filtert_nach_Name_statt_Wahlperiode()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(TestFactory.Seite(null, TestFactory.Person(247, "Rolf", "Mützenich")));

            var personen = await TestFactory.DipClient(handler.CreateClient()).SuchePersonenAsync("Mützenich").ToListAsync();

            Assert.Equal("247", Assert.Single(personen).Id);
            Assert.Contains("f.person=Mützenich", handler.AngefragteUrls[0]);
            Assert.DoesNotContain("f.wahlperiode", handler.AngefragteUrls[0]);
        }

        [Fact]
        public async Task Vorgaenge_seit_einem_Zeitpunkt_filtert_nach_Aktualisierung_in_UTC()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null));

            await TestFactory.DipClient(handler.CreateClient())
                .GetVorgaengeAsync(21, new DateTimeOffset(2026, 12, 2, 23, 0, 0, TimeSpan.FromHours(1))).ToListAsync();

            Assert.Contains("f.wahlperiode=21&f.aktualisiert.start=2026-12-02T22:00:00Z", handler.AngefragteUrls[0]);
        }

        [Fact]
        public async Task Vorgaenge_ohne_Zeitpunkt_holt_alle()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null));

            await TestFactory.DipClient(handler.CreateClient()).GetVorgaengeAsync(21).ToListAsync();

            Assert.DoesNotContain("f.aktualisiert", handler.AngefragteUrls[0]);
        }

        [Fact]
        public async Task Vorgangspositionen_ab_einem_Tag_filtert_nach_Datum()
        {
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null));

            await TestFactory.DipClient(handler.CreateClient())
                .GetVorgangspositionenAsync(21, new DateOnly(2026, 11, 26)).ToListAsync();

            Assert.Contains("f.dokumentart=Plenarprotokoll&f.datum.start=2026-11-26", handler.AngefragteUrls[0]);
        }

        [Fact]
        public async Task Vorgangspositionen_nur_aus_Plenarprotokollen_der_Wahlperiode()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithJson(TestFactory.Seite(null, TestFactory.Vorgangsposition(1, "Sportfördergesetz", "21/90")));

            var position = Assert.Single(await TestFactory.DipClient(handler.CreateClient()).GetVorgangspositionenAsync(21).ToListAsync());

            Assert.Contains("f.wahlperiode=21&f.dokumentart=Plenarprotokoll", handler.AngefragteUrls[0]);
            Assert.Single(position.NamentlicheBeschluesse);
            Assert.Equal("21/90", position.Fundstelle!.Dokumentnummer);
        }

        [Fact]
        public async Task Bot_Schutz_der_Bundestagsseite_wird_klar_gemeldet()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithHtml("<html><title>Enodia Verification</title></html>", HttpStatusCode.BadRequest);

            var fehler = await Assert.ThrowsAsync<DipApiException>(
                () => TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync());

            Assert.Contains("Bot-Schutz", fehler.Message);
        }

        [Fact]
        public async Task Abgelehnter_Key_wirft_mit_Hinweis_auf_user_secrets()
        {
            var handler = new FakeHttpMessageHandler().RespondWith(HttpStatusCode.Unauthorized);

            var fehler = await Assert.ThrowsAsync<DipApiException>(
                () => TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync());

            Assert.Contains("user-secrets", fehler.Message);
        }

        [Fact]
        public async Task Rate_Limit_wirft_mit_Statuscode()
        {
            var handler = new FakeHttpMessageHandler().RespondWith(HttpStatusCode.TooManyRequests);

            var fehler = await Assert.ThrowsAsync<DipApiException>(
                () => TestFactory.DipClient(handler.CreateClient()).GetPersonenAsync(21).ToListAsync());

            Assert.Contains("429", fehler.Message);
        }
    }
}

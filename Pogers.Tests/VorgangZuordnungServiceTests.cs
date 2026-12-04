using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Infrastructure.Services;

namespace Pogers.Tests
{
    public class VorgangZuordnungServiceTests
    {
        [Fact]
        public async Task Setzt_die_VorgangId_der_Abstimmung()
        {
            using var db = await BefuellteDbAsync();
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(337050, "Entwurf eines Gesetzes zur Förderung des Sports", "21/90")));

            var anzahl = await VerknuepfeAsync(db, handler);

            Assert.Equal(1, anzahl);
            using var pruef = db.NewContext();
            Assert.Equal(337050, (await pruef.Abstimmungen.SingleAsync()).VorgangId);
        }

        [Fact]
        public async Task Gleicht_ueber_das_Datum_ab_und_traegt_die_Sitzung_nach()
        {
            using var db = await BefuellteDbAsync();
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(2, "Entwurf eines Gesetzes zur Förderung des Sports", "21/89", datum: "2026-07-09"),
                TestFactory.Vorgangsposition(337050, "Ganz anderer Titel", "21/90")));
            using (var ctx = db.NewContext())
            {
                ctx.Vorgaenge.Add(new Vorgang { Id = 2, Titel = "Entwurf eines Gesetzes zur Förderung des Sports" });
                await ctx.SaveChangesAsync();
            }

            Assert.Equal(1, await VerknuepfeAsync(db, handler));

            using var pruef = db.NewContext();
            var abstimmung = await pruef.Abstimmungen.SingleAsync();
            Assert.Equal((337050, 90), (abstimmung.VorgangId, abstimmung.Sitzungsnr));
        }

        [Fact]
        public async Task Traegt_die_Sitzung_auch_bei_schon_verknuepften_Abstimmungen_nach()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                (await ctx.Abstimmungen.SingleAsync()).VorgangId = 337050;
                await ctx.SaveChangesAsync();
            }
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(337050, "Sportfördergesetz", "21/90")));

            await VerknuepfeAsync(db, handler);

            using var pruef = db.NewContext();
            Assert.Equal(90, (await pruef.Abstimmungen.SingleAsync()).Sitzungsnr);
        }

        [Fact]
        public async Task Verknuepft_ueber_die_Drucksache_aus_der_Erklaerung()
        {
            using var db = await BefuellteDbAsync(erklaerung: "<a href=\"https://dserver.bundestag.de/btd/21/066/2106637.pdf\">Entwurf</a>");
            using (var ctx = db.NewContext())
            {
                ctx.Vorgaenge.Add(new Vorgang { Id = 2, Titel = "Sportfördergesetz der Bundesregierung" });
                await ctx.SaveChangesAsync();
            }
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(2, "Sportfördergesetz der Bundesregierung", "21/90", drucksache: "21/4745"),
                TestFactory.Vorgangsposition(337050, "Ganz anderer Titel", "21/90", drucksache: "21/6637")));

            Assert.Equal(1, await VerknuepfeAsync(db, handler));

            using var pruef = db.NewContext();
            Assert.Equal(337050, (await pruef.Abstimmungen.SingleAsync()).VorgangId);
        }

        [Fact]
        public async Task Nimmt_die_Sitzung_vom_Vortag_wenn_die_Drucksache_passt()
        {
            using var db = await BefuellteDbAsync(erklaerung: "<a href=\"https://dserver.bundestag.de/btd/21/066/2106637.pdf\">Entwurf</a>");
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(337050, "Ganz anderer Titel", "21/89", datum: "2026-07-09", drucksache: "21/6637")));

            Assert.Equal(1, await VerknuepfeAsync(db, handler));

            using var pruef = db.NewContext();
            var abstimmung = await pruef.Abstimmungen.SingleAsync();
            Assert.Equal((337050, 89), (abstimmung.VorgangId, abstimmung.Sitzungsnr));
        }

        [Fact]
        public async Task Ignoriert_Positionen_ohne_namentliche_Abstimmung()
        {
            using var db = await BefuellteDbAsync();
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(337050, "Sportfördergesetz", "21/90", abstimmungsart: "Einfache Abstimmung")));

            Assert.Equal(0, await VerknuepfeAsync(db, handler));
        }

        [Fact]
        public async Task Ignoriert_Positionen_des_Bundesrats()
        {
            using var db = await BefuellteDbAsync();
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(337050, "Sportfördergesetz", "1067")));

            Assert.Equal(0, await VerknuepfeAsync(db, handler));
        }

        [Fact]
        public async Task Verknuepft_nicht_mit_einem_nicht_importierten_Vorgang()
        {
            using var db = await BefuellteDbAsync();
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(999999, "Sportfördergesetz", "21/90")));

            Assert.Equal(0, await VerknuepfeAsync(db, handler));
            using var pruef = db.NewContext();
            Assert.Null((await pruef.Abstimmungen.SingleAsync()).VorgangId);
        }

        [Fact]
        public async Task Vergleicht_das_Ergebnis_der_DIP_mit_den_eigenen_Stimmen()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                ctx.Vorgaenge.Add(new Vorgang { Id = 2, Titel = "Entwurf eines Gesetzes zur Förderung des Sports" });
                var abstimmung = await ctx.Abstimmungen.SingleAsync();
                for (var id = 1; id <= 3; id++)
                {
                    ctx.Personen.Add(new Person { Id = id, Vorname = "V", Nachname = $"N{id}" });
                    abstimmung.Stimmen.Add(new Stimme { PersonId = id, Ergebnis = id == 3 ? VoteResult.Nein : VoteResult.Ja });
                }
                await ctx.SaveChangesAsync();
            }
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null,
                TestFactory.Vorgangsposition(337050, "Entwurf eines Gesetzes zur Förderung des Sports", "21/90", ergebnis: "1:2:0"),
                TestFactory.Vorgangsposition(2, "Entwurf eines Gesetzes zur Förderung des Sports", "21/90", ergebnis: "2:1:0")));

            Assert.Equal(1, await VerknuepfeAsync(db, handler));
            using var pruef = db.NewContext();
            Assert.Equal(2, (await pruef.Abstimmungen.SingleAsync()).VorgangId);
        }

        [Fact]
        public async Task Fragt_die_DIP_nicht_wenn_alle_Abstimmungen_verknuepft_sind()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                var abstimmung = await ctx.Abstimmungen.SingleAsync();
                abstimmung.VorgangId = 337050;
                abstimmung.Sitzungsnr = 90;
                await ctx.SaveChangesAsync();
            }
            var handler = new FakeHttpMessageHandler();

            Assert.Equal(0, await VerknuepfeAsync(db, handler));
            Assert.Empty(handler.AngefragteUrls);
        }

        [Fact]
        public async Task Fragt_Positionen_erst_ab_dem_Vortag_der_fruehesten_offenen_Abstimmung_ab()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                ctx.Abstimmungen.Add(new Abstimmung
                {
                    AbgeordnetenwatchId = 6784, Wahlperiode = 21, Titel = "Spaeter", Datum = new DateOnly(2026, 11, 27)
                });
                await ctx.SaveChangesAsync();
            }
            var handler = new FakeHttpMessageHandler().RespondWithJson(TestFactory.Seite(null));

            await VerknuepfeAsync(db, handler);

            Assert.Contains("f.datum.start=2026-07-09", handler.AngefragteUrls[0]);
        }

        private static async Task<TestDb> BefuellteDbAsync(string? erklaerung = null)
        {
            var db = new TestDb();
            using var ctx = db.NewContext();
            ctx.Vorgaenge.Add(new Vorgang { Id = 337050, Titel = "Entwurf eines Gesetzes zur Förderung des Sports" });
            ctx.Abstimmungen.Add(new Abstimmung
            {
                AbgeordnetenwatchId = 6783, Wahlperiode = 21, Erklaerung = erklaerung,
                Titel = "Sportfördergesetz der Bundesregierung", Datum = new DateOnly(2026, 7, 10)
            });
            await ctx.SaveChangesAsync();
            return db;
        }

        private static async Task<int> VerknuepfeAsync(TestDb db, FakeHttpMessageHandler handler)
        {
            using var ctx = db.NewContext();
            var dienst = new VorgangZuordnungService(
                TestFactory.DipClient(handler.CreateClient()), ctx, TestFactory.Logger<VorgangZuordnungService>());
            return await dienst.VerknuepfeAsync(21);
        }
    }
}

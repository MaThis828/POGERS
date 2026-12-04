using Microsoft.EntityFrameworkCore;
using Pogers.Infrastructure.Services;

namespace Pogers.Tests
{
    public class ImportLaufServiceTests
    {
        private static readonly DateTimeOffset Nacht = new(2026, 12, 4, 2, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Ohne_Laeufe_gibt_es_keinen_letzten_Erfolg()
        {
            using var db = new TestDb();

            Assert.Null(await Dienst(db, Nacht).LetzterErfolgAsync(21));
        }

        [Fact]
        public async Task Merkt_sich_Beginn_und_Ende_eines_erfolgreichen_Laufs()
        {
            using var db = new TestDb();

            var id = await Dienst(db, Nacht).BeginneAsync(21);
            await Dienst(db, Nacht.AddMinutes(20)).BeendeAsync(id, erfolgreich: true);

            Assert.Equal(Nacht, await Dienst(db, Nacht).LetzterErfolgAsync(21));
            using var pruef = db.NewContext();
            var lauf = await pruef.ImportLaeufe.SingleAsync();
            Assert.Equal((21, Nacht, Nacht.AddMinutes(20), true), (lauf.Wahlperiode, lauf.Beginn, lauf.Ende, lauf.Erfolgreich));
        }

        [Fact]
        public async Task Gescheiterte_und_abgebrochene_Laeufe_zaehlen_nicht()
        {
            using var db = new TestDb();
            await LaufAsync(db, Nacht, erfolgreich: true);
            await LaufAsync(db, Nacht.AddDays(1), erfolgreich: false);
            await Dienst(db, Nacht.AddDays(2)).BeginneAsync(21);

            Assert.Equal(Nacht, await Dienst(db, Nacht).LetzterErfolgAsync(21));
        }

        [Fact]
        public async Task Nimmt_den_juengsten_Erfolg_der_Wahlperiode()
        {
            using var db = new TestDb();
            await LaufAsync(db, Nacht, erfolgreich: true);
            await LaufAsync(db, Nacht.AddDays(1), erfolgreich: true);
            await LaufAsync(db, Nacht.AddDays(2), erfolgreich: true, wahlperiode: 20);

            Assert.Equal(Nacht.AddDays(1), await Dienst(db, Nacht).LetzterErfolgAsync(21));
        }

        private static async Task LaufAsync(TestDb db, DateTimeOffset beginn, bool erfolgreich, int wahlperiode = 21)
        {
            var id = await Dienst(db, beginn).BeginneAsync(wahlperiode);
            await Dienst(db, beginn.AddMinutes(5)).BeendeAsync(id, erfolgreich);
        }

        private static ImportLaufService Dienst(TestDb db, DateTimeOffset jetzt) =>
            new(db.NewContext(), new FesteUhr(jetzt));

        private sealed class FesteUhr(DateTimeOffset jetzt) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => jetzt;
        }
    }
}

using Pogers.Core.Entities;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure.Services;

namespace Pogers.Tests
{
    public class StatusQueryServiceTests
    {
        [Fact]
        public async Task Zaehlt_Abstimmungen_Stimmen_und_Abgeordnete_mit_Stimmen()
        {
            using var db = await AbstimmungQueryServiceTests.TestdatenAsync();

            var stand = await new StatusQueryService(db.NewContext()).GetDatenstandAsync(21);

            Assert.Equal(new Datenstand(null, Abstimmungen: 2, Stimmen: 7, Abgeordnete: 5), stand);
        }

        [Fact]
        public async Task Letzter_Import_ist_das_Ende_des_juengsten_erfolgreichen_Laufs()
        {
            using var db = new TestDb();
            var ende = new DateTimeOffset(2026, 12, 4, 15, 9, 32, TimeSpan.Zero);
            using (var ctx = db.NewContext())
            {
                ctx.ImportLaeufe.AddRange(
                    Lauf(21, ende.AddDays(-1), true),
                    Lauf(21, ende, true),
                    Lauf(21, ende.AddDays(1), false),
                    Lauf(20, ende.AddDays(2), true));
                await ctx.SaveChangesAsync();
            }

            var stand = await new StatusQueryService(db.NewContext()).GetDatenstandAsync(21);

            Assert.Equal(ende, stand.LetzterImport);
        }

        private static ImportLauf Lauf(int wahlperiode, DateTimeOffset ende, bool erfolgreich) =>
            new() { Wahlperiode = wahlperiode, Beginn = ende.AddMinutes(-5), Ende = ende, Erfolgreich = erfolgreich };
    }
}

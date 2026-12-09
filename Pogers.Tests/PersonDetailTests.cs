using Pogers.Core.Entities;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure.Services;
using static Pogers.Tests.AbstimmungQueryServiceTests;

namespace Pogers.Tests
{
    /// <summary>
    /// Personenseite und Fraktionen, auf den Testdaten der Abstimmungsabfragen
    /// </summary>
    public class PersonDetailTests
    {
        [Fact]
        public async Task Unbekannte_Person_ist_null()
        {
            using var db = await TestdatenAsync();

            Assert.Null(await Dienst(db).GetPersonAsync(999, 21));
        }

        [Fact]
        public async Task Liefert_Stammdaten_und_Kennzahlen()
        {
            using var db = await TestdatenAsync();

            var klingbeil = (await Dienst(db).GetPersonAsync(Klingbeil, 21))!;

            Assert.Equal(new PersonDetail(Klingbeil, "Lars", "Klingbeil", null, "SPD",
                Abstimmungen: 2, Teilgenommen: 1, AnwesenheitProzent: 50.0, Abweichungen: 0, Ja: 1, Nein: 0, Enthaltung: 0), klingbeil);
        }

        [Fact]
        public async Task Zaehlt_Abweichungen_von_der_Fraktionsmehrheit()
        {
            using var db = await TestdatenAsync();

            var scholz = (await Dienst(db).GetPersonAsync(Scholz, 21))!;

            Assert.Equal((1, 100.0, 1, 1), (scholz.Abstimmungen, scholz.AnwesenheitProzent, scholz.Abweichungen, scholz.Nein));
        }

        [Fact]
        public async Task Wer_nicht_abstimmt_weicht_nicht_ab()
        {
            using var db = await TestdatenAsync();
            using (var ctx = db.NewContext())
            {
                var sport = ctx.Abstimmungen.Single(a => a.Titel == "Sport");
                ctx.Stimmen.Add(new Pogers.Core.Entities.Stimme
                {
                    AbstimmungId = sport.Id, PersonId = OhneStimme, Ergebnis = Pogers.Core.Entities.VoteResult.NichtAbgegeben
                });
                await ctx.SaveChangesAsync();
            }

            var person = (await Dienst(db).GetPersonAsync(OhneStimme, 21))!;

            Assert.Equal((1, 0, 0.0, 0), (person.Abstimmungen, person.Teilgenommen, person.AnwesenheitProzent, person.Abweichungen));
        }

        [Fact]
        public async Task Fraktion_ist_die_aktuelle_der_Wahlperiode()
        {
            using var db = await TestdatenAsync();

            Assert.Equal("CDU/CSU", (await Dienst(db).GetPersonAsync(Wechsler, 21))!.Fraktion);
        }

        [Fact]
        public async Task Ohne_Abstimmungen_gibt_es_keine_Anwesenheit()
        {
            using var db = await TestdatenAsync();

            var person = (await Dienst(db).GetPersonAsync(OhneStimme, 21))!;

            Assert.Equal((0, 0, (double?)null), (person.Abstimmungen, person.Teilgenommen, person.AnwesenheitProzent));
        }

        [Fact]
        public void Anwesenheit_wird_auf_eine_Nachkommastelle_gerundet()
        {
            Assert.Equal(66.7, PersonQueryService.Anteil(2, 3));
        }

        [Fact]
        public async Task Fraktionen_mit_Kurzform_Mitgliedern_und_Sitzen_der_juengsten_Abstimmung()
        {
            using var db = await TestdatenAsync();

            var fraktionen = await Dienst(db).GetFraktionenAsync(21);

            // Juengste Abstimmung ist "Haushalt": Klingbeil (SPD) und Merz (CDU/CSU)
            Assert.Equal(new[]
            {
                new FraktionItem("SPD", "spd", 3, 1),
                new FraktionItem("CDU/CSU", "cdu", 2, 1),
                new FraktionItem("fraktionslos", "fraktionslos", 1, 0)
            }, fraktionen);
        }

        [Fact]
        public async Task Mitglieder_zaehlen_nur_Personen_mit_Mandat()
        {
            using var db = await TestdatenAsync();
            using (var ctx = db.NewContext())
            {
                // Zweiter DIP-Eintrag eines Abgeordneten, ohne Mandat bei abgeordnetenwatch
                var spd = ctx.Fraktionen.Single(f => f.Name == "SPD");
                ctx.Personen.Add(new Person
                {
                    Id = 99, Vorname = "Lars", Nachname = "Klingbeil",
                    Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21, Fraktion = spd } }
                });
                await ctx.SaveChangesAsync();
            }

            var fraktionen = await Dienst(db).GetFraktionenAsync(21);

            Assert.Equal(3, fraktionen.Single(f => f.Name == "SPD").Mitglieder);
        }

        [Fact]
        public async Task Sitze_zaehlen_die_Fraktion_zum_Zeitpunkt_der_Abstimmung()
        {
            using var db = await TestdatenAsync();
            using (var ctx = db.NewContext())
            {
                var sport = ctx.Abstimmungen.Single(a => a.Titel == "Sport");
                sport.Datum = new DateOnly(2026, 12, 1);
                await ctx.SaveChangesAsync();
            }

            var fraktionen = await Dienst(db).GetFraktionenAsync(21);

            // Wechsler ist heute in der CDU/CSU, sass bei "Sport" aber in der SPD
            Assert.Equal(new[] { ("SPD", 3), ("CDU/CSU", 1), ("fraktionslos", 1) }, fraktionen.Select(f => (f.Name, f.Sitze)));
        }

        private static PersonQueryService Dienst(TestDb db)
        {
            var ctx = db.NewContext();
            return new PersonQueryService(ctx, new AbstimmungQueryService(ctx));
        }
    }
}

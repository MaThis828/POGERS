using Pogers.Core.Entities;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure.Services;

namespace Pogers.Tests
{
    public class AbstimmungQueryServiceTests
    {
        // Ids der Personen in den Testdaten
        internal const int Klingbeil = 1, Scholz = 2, Merz = 3, Lovelace = 4, Wechsler = 5, OhneStimme = 6;

        [Fact]
        public async Task Liste_enthaelt_nur_die_Wahlperiode_neueste_zuerst()
        {
            using var db = await TestdatenAsync();

            var liste = await Dienst(db).GetAbstimmungenAsync(21);

            Assert.Equal(new[] { "Haushalt", "Sport" }, liste.Select(a => a.Titel));
        }

        [Fact]
        public async Task Liste_zaehlt_die_Stimmen_je_Ergebnis()
        {
            using var db = await TestdatenAsync();

            var sport = (await Dienst(db).GetAbstimmungenAsync(21)).Single(a => a.Titel == "Sport");

            Assert.Equal((3, 1, 1, 0, 0), (sport.Ja, sport.Nein, sport.Enthaltung, sport.Ungueltig, sport.NichtAbgegeben));
            Assert.Equal((new DateOnly(2026, 7, 10), 21, 90, true), (sport.Datum, sport.Wahlperiode, sport.Sitzungsnr, sport.Angenommen));
        }

        [Fact]
        public async Task Themen_kommen_als_Liste_und_ohne_Themen_leer()
        {
            using var db = await TestdatenAsync();

            var liste = await Dienst(db).GetAbstimmungenAsync(21);

            Assert.Equal(new[] { "Sport", "Finanzen" }, liste.Single(a => a.Titel == "Sport").Themen);
            Assert.Empty(liste.Single(a => a.Titel == "Haushalt").Themen);
        }

        [Fact]
        public async Task Detail_einer_unbekannten_Abstimmung_ist_null()
        {
            using var db = await TestdatenAsync();

            Assert.Null(await Dienst(db).GetAbstimmungAsync(999));
        }

        [Fact]
        public async Task Detail_liefert_Erklaerung_Quelle_und_Vorgang()
        {
            using var db = await TestdatenAsync();

            var sport = (await Dienst(db).GetAbstimmungAsync(await IdAsync(db, "Sport")))!;

            Assert.Equal(("<p>Erklaerung</p>", "https://aw.test/1", 90), (sport.Erklaerung, sport.QuelleUrl, sport.Sitzungsnr));
            Assert.Equal(new VorgangVerweis(337050, "Sportfoerdergesetz", "https://dip.bundestag.de/vorgang/-/337050"), sport.Vorgang);
        }

        [Fact]
        public async Task Detail_ohne_Vorgang_hat_keinen_Verweis()
        {
            using var db = await TestdatenAsync();

            var haushalt = (await Dienst(db).GetAbstimmungAsync(await IdAsync(db, "Haushalt")))!;

            Assert.Null(haushalt.Vorgang);
            Assert.Null(haushalt.Angenommen);
        }

        [Fact]
        public async Task Ergebnis_je_Fraktion_zaehlt_die_Fraktion_zum_Zeitpunkt_der_Abstimmung()
        {
            using var db = await TestdatenAsync();

            var sport = (await Dienst(db).GetAbstimmungAsync(await IdAsync(db, "Sport")))!;

            Assert.Equal(new[]
            {
                new FraktionsErgebnis("SPD", 2, 1, 0, 0, 0),
                new FraktionsErgebnis("CDU/CSU", 1, 0, 0, 0, 0),
                new FraktionsErgebnis("fraktionslos", 0, 0, 1, 0, 0)
            }, sport.ErgebnisJeFraktion);
        }

        [Fact]
        public async Task Stimmen_sind_nach_Nachname_sortiert_mit_Fraktion_zum_Zeitpunkt()
        {
            using var db = await TestdatenAsync();

            var sport = (await Dienst(db).GetAbstimmungAsync(await IdAsync(db, "Sport")))!;

            Assert.Equal(new[] { "Klingbeil", "Lovelace", "Merz", "Scholz", "Wechsler" }, sport.Stimmen.Select(s => s.Nachname));
            Assert.Equal(new StimmeItem(Wechsler, "Willi", "Wechsler", "SPD", VoteResult.Ja), sport.Stimmen[^1]);
        }

        [Fact]
        public async Task Ohne_Fraktion_an_der_Stimme_gilt_die_der_Wahlperiode()
        {
            using var db = await TestdatenAsync();

            var haushalt = (await Dienst(db).GetAbstimmungAsync(await IdAsync(db, "Haushalt")))!;

            Assert.Equal("SPD", haushalt.Stimmen.Single(s => s.PersonId == Klingbeil).Fraktion);
            Assert.Contains(new FraktionsErgebnis("SPD", 0, 0, 0, 0, 1), haushalt.ErgebnisJeFraktion);
        }

        [Fact]
        public async Task Stimmen_einer_unbekannten_Person_sind_null()
        {
            using var db = await TestdatenAsync();

            Assert.Null(await Dienst(db).GetStimmenVonPersonAsync(999, 21));
        }

        [Fact]
        public async Task Person_ohne_Stimmen_hat_eine_leere_Liste()
        {
            using var db = await TestdatenAsync();

            Assert.Empty((await Dienst(db).GetStimmenVonPersonAsync(OhneStimme, 21))!);
        }

        [Fact]
        public async Task Stimmen_einer_Person_neueste_zuerst_nur_aus_der_Wahlperiode()
        {
            using var db = await TestdatenAsync();

            var stimmen = (await Dienst(db).GetStimmenVonPersonAsync(Klingbeil, 21))!;

            Assert.Equal(new[] { ("Haushalt", VoteResult.NichtAbgegeben), ("Sport", VoteResult.Ja) },
                stimmen.Select(s => (s.Titel, s.Ergebnis)));
        }

        [Fact]
        public async Task Stimmen_einer_Person_nennen_die_Mehrheit_ihrer_Fraktion()
        {
            using var db = await TestdatenAsync();

            var scholz = Assert.Single((await Dienst(db).GetStimmenVonPersonAsync(Scholz, 21))!);

            Assert.Equal(("SPD", VoteResult.Nein, VoteResult.Ja, true),
                (scholz.Fraktion, scholz.Ergebnis, scholz.Fraktionsmehrheit, scholz.Abweichend));
        }

        [Fact]
        public async Task Mit_der_Fraktion_gestimmt_ist_keine_Abweichung()
        {
            using var db = await TestdatenAsync();

            var stimmen = (await Dienst(db).GetStimmenVonPersonAsync(Klingbeil, 21))!;

            Assert.All(stimmen, s => Assert.False(s.Abweichend));
        }

        [Fact]
        public async Task Fraktionsmehrheit_zaehlt_die_Fraktion_zum_Zeitpunkt_der_Abstimmung()
        {
            using var db = await TestdatenAsync();

            var wechsler = Assert.Single((await Dienst(db).GetStimmenVonPersonAsync(Wechsler, 21))!);

            Assert.Equal(("SPD", VoteResult.Ja), (wechsler.Fraktion, wechsler.Fraktionsmehrheit));
        }

        [Theory]
        [InlineData(Lovelace, "Sport")]
        [InlineData(Klingbeil, "Haushalt")]
        public async Task Ohne_eindeutige_Mehrheit_oder_fraktionslos_gibt_es_keine(int personId, string titel)
        {
            using var db = await TestdatenAsync();

            var stimme = (await Dienst(db).GetStimmenVonPersonAsync(personId, 21))!.Single(s => s.Titel == titel);

            Assert.Null(stimme.Fraktionsmehrheit);
        }

        private static AbstimmungQueryService Dienst(TestDb db) => new(db.NewContext());

        private static async Task<int> IdAsync(TestDb db, string titel)
        {
            using var ctx = db.NewContext();
            return ctx.Abstimmungen.Single(a => a.Titel == titel).Id;
        }

        // Sport: SPD 2 Ja (Klingbeil, Wechsler) 1 Nein (Scholz), CDU/CSU 1 Ja (Merz), fraktionslos 1 Enthaltung.
        // Wechsler ist heute in der CDU/CSU, stimmte aber als SPD-Mitglied ab.
        internal static async Task<TestDb> TestdatenAsync()
        {
            var db = new TestDb();
            using var ctx = db.NewContext();

            var spd = new Fraktion { Name = "SPD" };
            var cdu = new Fraktion { Name = "CDU/CSU" };
            var los = new Fraktion { Name = "fraktionslos" };
            var linke = new Fraktion { Name = "DIE LINKE." };

            var personen = new Dictionary<int, Person>
            {
                [Klingbeil] = Person(Klingbeil, "Lars", "Klingbeil", spd),
                [Scholz] = Person(Scholz, "Olaf", "Scholz", spd),
                [Merz] = Person(Merz, "Friedrich", "Merz", cdu),
                [Lovelace] = Person(Lovelace, "Ada", "Lovelace", los),
                [Wechsler] = Person(Wechsler, "Willi", "Wechsler", cdu),
                [OhneStimme] = Person(OhneStimme, "Otto", "Ohnestimme", spd)
            };
            ctx.Personen.AddRange(personen.Values);
            ctx.Vorgaenge.Add(new Vorgang { Id = 337050, Titel = "Sportfoerdergesetz" });

            ctx.Abstimmungen.AddRange(
                new Abstimmung
                {
                    AbgeordnetenwatchId = 1, Wahlperiode = 21, Titel = "Sport", Datum = new DateOnly(2026, 7, 10),
                    Sitzungsnr = 90, Themen = "Sport, Finanzen", Angenommen = true, VorgangId = 337050,
                    Erklaerung = "<p>Erklaerung</p>", QuelleUrl = "https://aw.test/1",
                    Stimmen =
                    {
                        Stimme(personen[Klingbeil], spd, VoteResult.Ja),
                        Stimme(personen[Scholz], spd, VoteResult.Nein),
                        Stimme(personen[Merz], cdu, VoteResult.Ja),
                        Stimme(personen[Lovelace], los, VoteResult.Enthaltung),
                        Stimme(personen[Wechsler], spd, VoteResult.Ja)
                    }
                },
                new Abstimmung
                {
                    AbgeordnetenwatchId = 2, Wahlperiode = 21, Titel = "Haushalt", Datum = new DateOnly(2026, 11, 27),
                    Stimmen =
                    {
                        Stimme(personen[Klingbeil], null, VoteResult.NichtAbgegeben),
                        Stimme(personen[Merz], cdu, VoteResult.Nein)
                    }
                },
                new Abstimmung
                {
                    AbgeordnetenwatchId = 3, Wahlperiode = 20, Titel = "Alt", Datum = new DateOnly(2024, 1, 1),
                    Stimmen = { Stimme(personen[Klingbeil], linke, VoteResult.Ja) }
                });

            await ctx.SaveChangesAsync();
            return db;
        }

        private static Person Person(int id, string vorname, string nachname, Fraktion fraktion) => new()
        {
            Id = id, Vorname = vorname, Nachname = nachname,
            Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21, Fraktion = fraktion, AbgeordnetenwatchMandatId = 1000 + id } }
        };

        private static Stimme Stimme(Person person, Fraktion? fraktion, VoteResult ergebnis) =>
            new() { Person = person, Fraktion = fraktion, Ergebnis = ergebnis };
    }
}

using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Infrastructure.Abgeordnetenwatch;
using Pogers.Infrastructure.Dip;
using Pogers.Infrastructure.Services;

namespace Pogers.Tests
{
    public class AbstimmungImportServiceTests
    {
        [Fact]
        public async Task Legt_die_Abstimmung_mit_allen_Angaben_an()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(6783), Stimme(70826, "yes"));

            Assert.Equal(1, await ImportiereAsync(db, aw));

            using var pruef = db.NewContext();
            var abstimmung = await pruef.Abstimmungen.SingleAsync();
            Assert.Equal((6783, 21, "Bundeshaushalt 2027", new DateOnly(2026, 11, 27)),
                (abstimmung.AbgeordnetenwatchId, abstimmung.Wahlperiode, abstimmung.Titel, abstimmung.Datum));
            Assert.Equal(("Arbeit, Finanzen", "<p>Text</p>", true, "https://aw.test/6783", (int?)null),
                (abstimmung.Themen, abstimmung.Erklaerung, abstimmung.Angenommen, abstimmung.QuelleUrl, abstimmung.Sitzungsnr));
        }

        [Fact]
        public async Task Verlinkt_die_Seite_fuer_Besucher_statt_der_Api_Adresse()
        {
            using var db = await BefuellteDbAsync();
            var dto = Abstimmung(6783) with { AbgeordnetenwatchUrl = "https://api.abgeordnetenwatch.de/bundestag/21/abstimmungen/bundeshaushalt-2027" };

            await ImportiereAsync(db, new FakeAw().MitAbstimmung(dto, Stimme(70826, "yes")));

            using var pruef = db.NewContext();
            Assert.Equal("https://www.abgeordnetenwatch.de/bundestag/21/abstimmungen/bundeshaushalt-2027",
                (await pruef.Abstimmungen.SingleAsync()).QuelleUrl);
        }

        [Fact]
        public async Task Bildet_die_Stimmen_mit_der_Fraktion_zum_Zeitpunkt_der_Abstimmung_ab()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(6783),
                Stimme(70826, "yes", "SPD"), Stimme(70827, "no", "CDU/CSU"), Stimme(70828, "abstain", "SPD"), Stimme(70829, "no_show", "SPD"));

            await ImportiereAsync(db, aw);

            using var pruef = db.NewContext();
            var stimmen = await pruef.Stimmen.Include(s => s.Person).Include(s => s.Fraktion).OrderBy(s => s.PersonId).ToListAsync();
            Assert.Equal(
                new[] { ("Scholz", VoteResult.Ja, "SPD"), ("Merz", VoteResult.Nein, "CDU/CSU"), ("Klingbeil", VoteResult.Enthaltung, "SPD"), ("Storch", VoteResult.NichtAbgegeben, "SPD") },
                stimmen.Select(s => (s.Person.Nachname, s.Ergebnis, s.Fraktion!.Name)));
        }

        [Fact]
        public async Task Ordnet_Mandate_einmal_per_Name_zu_und_danach_ueber_die_Id()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(1), Stimme(70826, "yes"));
            await ImportiereAsync(db, aw);

            aw.MitAbstimmung(Abstimmung(2), Stimme(70826, "no"));
            aw.MandatAnfragen.Clear();
            await ImportiereAsync(db, aw);

            Assert.Empty(aw.MandatAnfragen);
            using var pruef = db.NewContext();
            Assert.Equal(70826, (await pruef.PersonWahlperioden.SingleAsync(pw => pw.PersonId == 1)).AbgeordnetenwatchMandatId);
            Assert.Equal(2, await pruef.Stimmen.CountAsync(s => s.PersonId == 1));
        }

        [Fact]
        public async Task Findet_abweichend_geschriebene_Namen()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(1), Stimme(70829, "yes", "AfD"));

            await ImportiereAsync(db, aw);

            using var pruef = db.NewContext();
            Assert.Equal(4, (await pruef.Stimmen.SingleAsync()).PersonId);
        }

        [Fact]
        public async Task Laedt_bekannte_Abstimmungen_nicht_erneut()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(1), Stimme(70826, "yes"));
            await ImportiereAsync(db, aw);
            aw.StimmAnfragen.Clear();

            Assert.Equal(0, await ImportiereAsync(db, aw));
            Assert.Empty(aw.StimmAnfragen);
        }

        [Fact]
        public async Task Unbekannte_Mandate_werden_uebersprungen_und_im_Lauf_nur_einmal_angefragt()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw()
                .MitPolitiker(99, 999, "Unbe", "Kannt", "SPD")
                .MitAbstimmung(Abstimmung(1), Stimme(70826, "yes"), Stimme(99, "yes"))
                .MitAbstimmung(Abstimmung(2), Stimme(70826, "no"), Stimme(99, "no"));

            Assert.Equal(2, await ImportiereAsync(db, aw));

            Assert.Equal(1, aw.MandatAnfragen.Count(ids => ids.Contains(99)));
            using var pruef = db.NewContext();
            Assert.Equal(2, await pruef.Stimmen.CountAsync());
        }

        [Fact]
        public async Task Fehlt_eine_Person_wird_sie_in_der_DIP_nachgeschlagen_und_angelegt()
        {
            using var db = await BefuellteDbAsync();
            var dip = new FakeDip(Dto(1066, "Rolf", "Mützenich", null));
            var aw = new FakeAw()
                .MitPolitiker(70900, 900, "Rolf", "Mützenich", "SPD")
                .MitAbstimmung(Abstimmung(1), Stimme(70900, "yes"));

            await ImportiereAsync(db, aw, dip);

            using var pruef = db.NewContext();
            var mitglied = await pruef.PersonWahlperioden.Include(pw => pw.Person).SingleAsync(pw => pw.PersonId == 1066);
            Assert.Equal(("Mützenich", 70900), (mitglied.Person.Nachname, mitglied.AbgeordnetenwatchMandatId));
            Assert.Equal(new[] { "Mützenich" }, dip.Suchen);
        }

        [Fact]
        public async Task Ein_Fehler_der_DIP_beim_Nachschlagen_stoppt_den_Import_nicht()
        {
            using var db = await BefuellteDbAsync();
            var dip = new FakeDip { Fehler = new DipApiException("Bot-Schutz") };
            var aw = new FakeAw()
                .MitPolitiker(70900, 900, "Rolf", "Mützenich", "SPD")
                .MitAbstimmung(Abstimmung(1), Stimme(70826, "yes"), Stimme(70900, "yes"));

            Assert.Equal(1, await ImportiereAsync(db, aw, dip));

            using var pruef = db.NewContext();
            Assert.Equal(1, await pruef.Stimmen.CountAsync());
        }

        [Fact]
        public async Task Traegt_eine_fehlende_Fraktion_aus_der_Stimme_nach()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(1), Stimme(70827, "yes", "CDU/CSU"));

            await ImportiereAsync(db, aw);

            using var pruef = db.NewContext();
            var merz = await pruef.PersonWahlperioden.Include(pw => pw.Fraktion).SingleAsync(pw => pw.PersonId == 2);
            Assert.Equal("CDU/CSU", merz.Fraktion!.Name);
        }

        [Fact]
        public async Task Legt_eine_neue_Fraktion_ohne_Periodenzusatz_an()
        {
            using var db = await BefuellteDbAsync();
            var aw = new FakeAw().MitAbstimmung(Abstimmung(1), Stimme(70826, "yes", "BÜNDNIS 90/­DIE GRÜNEN"));

            await ImportiereAsync(db, aw);

            using var pruef = db.NewContext();
            Assert.Contains("BÜNDNIS 90/DIE GRÜNEN", await pruef.Fraktionen.Select(f => f.Name).ToListAsync());
        }

        [Fact]
        public async Task Ein_schon_vergebenes_Mandat_wird_nicht_einer_zweiten_Person_zugeordnet()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                (await ctx.PersonWahlperioden.SingleAsync(pw => pw.PersonId == 1)).AbgeordnetenwatchMandatId = 12345;
                await ctx.SaveChangesAsync();
            }
            var aw = new FakeAw().MitAbstimmung(Abstimmung(1), Stimme(70826, "yes"));

            await ImportiereAsync(db, aw);

            using var pruef = db.NewContext();
            Assert.Equal(12345, (await pruef.PersonWahlperioden.SingleAsync(pw => pw.PersonId == 1)).AbgeordnetenwatchMandatId);
            Assert.Equal(0, await pruef.Stimmen.CountAsync());
        }

        private static AbstimmungDto Abstimmung(int id) =>
            new(id, "Bundeshaushalt 2027", $"https://aw.test/{id}", true, "<p>Text</p>", new DateOnly(2026, 11, 27),
                new List<AwVerweis> { new(1, "Arbeit"), new(2, "Finanzen") });

        private static StimmeDto Stimme(int mandatId, string stimme, string fraktion = "SPD") =>
            new(mandatId * 10, new AwVerweis(mandatId, $"Mandat {mandatId}"), stimme,
                new AwVerweis(1, $"{fraktion} (Bundestag 2025 - 2029)"));

        private static PersonDto Dto(int id, string vorname, string nachname, string? titel, string fraktion = "SPD") =>
            new(id.ToString(), vorname, nachname, titel, new List<string> { fraktion }, null, null);

        // Scholz, Merz ohne Fraktion, Klingbeil, Storch; abgeordnetenwatch kennt sie als Mandate 70826 bis 70829
        private static async Task<TestDb> BefuellteDbAsync()
        {
            var db = new TestDb();
            using var ctx = db.NewContext();
            var spd = new Fraktion { Name = "SPD" };
            ctx.Fraktionen.AddRange(spd, new Fraktion { Name = "CDU/CSU" }, new Fraktion { Name = "AfD" });
            ctx.Personen.AddRange(
                new Person { Id = 1, Vorname = "Olaf", Nachname = "Scholz", Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21, Fraktion = spd } } },
                new Person { Id = 2, Vorname = "Friedrich", Nachname = "Merz", Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21 } } },
                new Person { Id = 3, Vorname = "Lars", Nachname = "Klingbeil", Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21, Fraktion = spd } } },
                new Person { Id = 4, Vorname = "Beatrix", Nachname = "Storch", Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21 } } });
            await ctx.SaveChangesAsync();
            return db;
        }

        private static async Task<int> ImportiereAsync(TestDb db, FakeAw aw, FakeDip? dip = null)
        {
            using var ctx = db.NewContext();
            var dienst = new AbstimmungImportService(aw, dip ?? new FakeDip(), ctx, TestFactory.Logger<AbstimmungImportService>());
            return await dienst.ImportAsync(21);
        }

        private sealed class FakeAw : IAbgeordnetenwatchClient
        {
            private readonly List<AbstimmungDto> _abstimmungen = new();
            private readonly Dictionary<int, List<StimmeDto>> _stimmen = new();
            private readonly Dictionary<int, MandatDto> _mandate = new();
            private readonly Dictionary<int, PolitikerDto> _politiker = new();

            public List<int> StimmAnfragen { get; } = new();
            public List<IReadOnlyCollection<int>> MandatAnfragen { get; } = new();

            public FakeAw()
            {
                MitPolitiker(70826, 826, "Olaf", "Scholz", "SPD");
                MitPolitiker(70827, 827, "Friedrich", "Merz", "CDU/CSU");
                MitPolitiker(70828, 828, "Lars", "Klingbeil", "SPD");
                MitPolitiker(70829, 829, "Beatrix", "von Storch", "AfD");
            }

            public FakeAw MitPolitiker(int mandatId, int politikerId, string vorname, string nachname, string fraktion)
            {
                _mandate[mandatId] = new MandatDto(mandatId, new AwVerweis(politikerId, $"{vorname} {nachname}"),
                    new List<FraktionsmitgliedschaftDto> { new(new AwVerweis(1, $"{fraktion} (Bundestag 2025 - 2029)"), new DateOnly(2025, 3, 25), null) });
                _politiker[politikerId] = new PolitikerDto(politikerId, vorname, nachname, null);
                return this;
            }

            public FakeAw MitAbstimmung(AbstimmungDto abstimmung, params StimmeDto[] stimmen)
            {
                _abstimmungen.Add(abstimmung);
                _stimmen[abstimmung.Id] = stimmen.ToList();
                return this;
            }

            public Task<IReadOnlyList<AbstimmungDto>> GetAbstimmungenAsync(int wahlperiode, CancellationToken ct = default) =>
                Task.FromResult<IReadOnlyList<AbstimmungDto>>(_abstimmungen.ToList());

            public Task<IReadOnlyList<StimmeDto>> GetStimmenAsync(int abstimmungId, CancellationToken ct = default)
            {
                StimmAnfragen.Add(abstimmungId);
                return Task.FromResult<IReadOnlyList<StimmeDto>>(_stimmen[abstimmungId]);
            }

            public Task<IReadOnlyList<MandatDto>> GetMandateAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
            {
                MandatAnfragen.Add(ids.ToList());
                return Task.FromResult<IReadOnlyList<MandatDto>>(ids.Where(_mandate.ContainsKey).Select(id => _mandate[id]).ToList());
            }

            public Task<IReadOnlyList<PolitikerDto>> GetPolitikerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
                Task.FromResult<IReadOnlyList<PolitikerDto>>(ids.Where(_politiker.ContainsKey).Select(id => _politiker[id]).ToList());
        }

        // Namenssuche wie f.person: liefert alle Personen mit diesem Nachnamen
        private sealed class FakeDip(params PersonDto[] personen) : IDipApiClient
        {
            public List<string> Suchen { get; } = new();

            public Exception? Fehler { get; init; }

            public IAsyncEnumerable<PersonDto> GetPersonenAsync(int wahlperiode, CancellationToken ct = default) =>
                throw new NotSupportedException();

            public IAsyncEnumerable<VorgangDto> GetVorgaengeAsync(int wahlperiode, DateTimeOffset? geaendertSeit = null, CancellationToken ct = default) =>
                throw new NotSupportedException();

            public IAsyncEnumerable<VorgangspositionDto> GetVorgangspositionenAsync(int wahlperiode, DateOnly? ab = null, CancellationToken ct = default) =>
                throw new NotSupportedException();

            public IAsyncEnumerable<PersonDto> SuchePersonenAsync(string name, CancellationToken ct = default)
            {
                Suchen.Add(name);
                if (Fehler is not null)
                    throw Fehler;
                return personen.Where(p => p.Nachname == name).AlsAsync();
            }
        }
    }
}

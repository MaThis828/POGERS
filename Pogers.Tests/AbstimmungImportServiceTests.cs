using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure.Bundestag;
using Pogers.Infrastructure.Dip;
using Pogers.Infrastructure.Services;

namespace Pogers.Tests
{
    public class AbstimmungImportServiceTests
    {
        private static readonly AbstimmungsLink Link =
            new(new DateOnly(2026, 10, 15), "Änderung des Brennstoffemissionshandelsgesetzes", "https://bundestag.test/20261015_3_xls.xlsx");

        [Fact]
        public void Tabelle_liest_Kopf_Namen_und_Ergebnis()
        {
            using var datei = new MemoryStream(Xlsx(
                ("CDU/CSU", "Abraham", "Knut", "ja"),
                ("BÜ90/GR", "Müller (Erlangen)", "Michael", "nein"),
                ("SPD", "Scholz", "Olaf", "enthaltung"),
                ("AfD", "Hahn", "Ingo", "ungueltig"),
                ("SPD", "Klingbeil", "Lars", "")));

            var zeilen = AbstimmungsTabelle.Lies(datei);

            Assert.Equal(5, zeilen.Count);
            Assert.Equal((21, 102, 4), (zeilen[0].Wahlperiode, zeilen[0].Sitzungsnr, zeilen[0].Abstimmnr));
            Assert.Equal(("BÜ90/GR", "Müller (Erlangen)", "Michael"), (zeilen[1].Fraktion, zeilen[1].Nachname, zeilen[1].Vorname));
            Assert.Equal(
                new[] { VoteResult.Ja, VoteResult.Nein, VoteResult.Enthaltung, VoteResult.Ungueltig, VoteResult.NichtAbgegeben },
                zeilen.Select(z => z.Ergebnis));
        }

        [Fact]
        public async Task Legt_die_Abstimmung_mit_Kopf_aus_der_Datei_und_allen_Stimmen_an()
        {
            using var db = await BefuellteDbAsync();

            var neu = await ImportiereAsync(db, Xlsx(
                ("CDU/CSU", "Merz", "Friedrich", "ja"),
                ("SPD", "Scholz", "Olaf", "nein")));

            Assert.True(neu);
            using var pruef = db.NewContext();
            var abstimmung = await pruef.Abstimmungen.Include(a => a.Stimmen).SingleAsync();
            Assert.Equal((21, 102, 4), (abstimmung.Wahlperiode, abstimmung.Sitzungsnr, abstimmung.Abstimmnr));
            Assert.Equal(Link.Titel, abstimmung.Titel);
            Assert.Equal(Link.Datum, abstimmung.Datum);
            Assert.Equal(Link.XlsxUrl, abstimmung.QuelleUrl);
            Assert.Equal(
                new[] { (1, VoteResult.Ja), (2, VoteResult.Nein) },
                abstimmung.Stimmen.OrderBy(s => s.PersonId).Select(s => (s.PersonId, s.Ergebnis)));
        }

        [Fact]
        public async Task Uebernimmt_eine_fehlende_Fraktion_aus_der_Liste()
        {
            using var db = await BefuellteDbAsync();

            await ImportiereAsync(db, Xlsx(("CDU/CSU", "Merz", "Friedrich", "ja")));

            using var pruef = db.NewContext();
            var merz = await pruef.PersonWahlperioden.Include(pw => pw.Fraktion).SingleAsync(pw => pw.PersonId == 1);
            Assert.Equal("CDU/CSU", merz.Fraktion!.Name);
        }

        [Fact]
        public async Task Legt_fuer_Kurzformen_keine_neue_Fraktion_an()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                ctx.Personen.Add(new Person { Id = 3, Vorname = "Katharina", Nachname = "Dröge",
                    Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21 } } });
                ctx.Fraktionen.Add(new Fraktion { Name = "BÜNDNIS 90/DIE GRÜNEN" });
                await ctx.SaveChangesAsync();
            }

            await ImportiereAsync(db, Xlsx(("BÜ90/GR", "Dröge", "Katharina", "nein")));

            using var pruef = db.NewContext();
            var droege = await pruef.PersonWahlperioden.Include(pw => pw.Fraktion).SingleAsync(pw => pw.PersonId == 3);
            Assert.Equal("BÜNDNIS 90/DIE GRÜNEN", droege.Fraktion!.Name);
            Assert.DoesNotContain(await pruef.Fraktionen.Select(f => f.Name).ToListAsync(), n => n == "BÜ90/GR");
        }

        [Fact]
        public async Task Unbekannte_Namen_werden_uebersprungen()
        {
            using var db = await BefuellteDbAsync();

            await ImportiereAsync(db, Xlsx(
                ("SPD", "Scholz", "Olaf", "ja"),
                ("SPD", "Unbekannt", "Niemand", "ja")));

            using var pruef = db.NewContext();
            Assert.Equal(1, await pruef.Stimmen.CountAsync());
        }

        [Fact]
        public async Task Fehlt_eine_Person_wird_sie_in_der_DIP_nachgeschlagen_und_angelegt()
        {
            using var db = await BefuellteDbAsync();
            var dip = new FakeDip(
                Dto(247, "Rolf", "Mützenich", "Dr. Rolf Mützenich, MdB, SPD"),
                Dto(9999, "Hans", "Mützenich", null));

            await ImportiereAsync(db, Xlsx(("SPD", "Mützenich", "Rolf", "ja")), dip: dip);

            using var pruef = db.NewContext();
            var person = await pruef.Personen.Include(p => p.Wahlperioden).ThenInclude(pw => pw.Fraktion).SingleAsync(p => p.Id == 247);
            Assert.Equal(("Rolf", "Mützenich", "Dr."), (person.Vorname, person.Nachname, person.Titel));
            var mitgliedschaft = Assert.Single(person.Wahlperioden);
            Assert.Equal((21, "SPD"), (mitgliedschaft.Wahlperiode, mitgliedschaft.Fraktion!.Name));
            Assert.Equal(VoteResult.Ja, (await pruef.Stimmen.SingleAsync()).Ergebnis);
            Assert.False(await pruef.Personen.AnyAsync(p => p.Id == 9999));
            Assert.Equal(new[] { "Mützenich" }, dip.Suchen);
        }

        [Fact]
        public async Task Nachschlagen_sucht_ohne_Ortszusatz()
        {
            using var db = await BefuellteDbAsync();
            var dip = new FakeDip(Dto(585, "Christian", "Stetten", null));

            await ImportiereAsync(db, Xlsx(("CDU/CSU", "Stetten (Künzelsau)", "Christian", "nein")), dip: dip);

            Assert.Equal(new[] { "Stetten" }, dip.Suchen);
            using var pruef = db.NewContext();
            Assert.Equal(585, (await pruef.Stimmen.SingleAsync()).PersonId);
        }

        [Fact]
        public async Task Bekannte_Person_ohne_diese_Wahlperiode_bekommt_nur_die_Mitgliedschaft()
        {
            using var db = await BefuellteDbAsync();
            using (var ctx = db.NewContext())
            {
                ctx.Personen.Add(new Person { Id = 247, Vorname = "Rolf", Nachname = "Mützenich",
                    Wahlperioden = { new PersonWahlperiode { Wahlperiode = 20 } } });
                await ctx.SaveChangesAsync();
            }

            await ImportiereAsync(db, Xlsx(("SPD", "Mützenich", "Rolf", "ja")),
                dip: new FakeDip(Dto(247, "Rolf", "Mützenich", null)));

            using var pruef = db.NewContext();
            Assert.Equal(new[] { 20, 21 },
                await pruef.PersonWahlperioden.Where(pw => pw.PersonId == 247).Select(pw => pw.Wahlperiode).OrderBy(w => w).ToListAsync());
            Assert.Equal(247, (await pruef.Stimmen.SingleAsync()).PersonId);
        }

        [Fact]
        public async Task Mehrdeutige_DIP_Treffer_werden_nicht_angelegt()
        {
            using var db = await BefuellteDbAsync();
            var dip = new FakeDip(
                Dto(100, "Peter", "Müller", null, "CDU/CSU"),
                Dto(200, "Peter", "Müller", null, "SPD"));

            await ImportiereAsync(db, Xlsx(("AfD", "Müller", "Peter", "ja")), dip: dip);

            using var pruef = db.NewContext();
            Assert.False(await pruef.Stimmen.AnyAsync());
            Assert.False(await pruef.Personen.AnyAsync(p => p.Id == 100 || p.Id == 200));
        }

        [Fact]
        public async Task Zweiter_Import_derselben_Datei_laedt_nichts_herunter()
        {
            using var db = await BefuellteDbAsync();
            await ImportiereAsync(db, Xlsx(("SPD", "Scholz", "Olaf", "ja")));

            var client = new FakeListe(Xlsx(("SPD", "Scholz", "Olaf", "ja")));
            using var ctx = db.NewContext();
            var neu = await new AbstimmungImportService(client, new FakeDip(), ctx, TestFactory.Logger<AbstimmungImportService>()).ImportAsync(Link);

            Assert.False(neu);
            Assert.Equal(0, client.Downloads);
        }

        [Fact]
        public async Task Dieselbe_Abstimmung_unter_anderer_URL_wird_nicht_doppelt_angelegt()
        {
            using var db = await BefuellteDbAsync();
            await ImportiereAsync(db, Xlsx(("SPD", "Scholz", "Olaf", "ja")));

            var neu = await ImportiereAsync(db, Xlsx(("SPD", "Scholz", "Olaf", "ja")), Link with { XlsxUrl = "https://bundestag.test/kopie.xlsx" });

            Assert.False(neu);
            using var pruef = db.NewContext();
            Assert.Equal(1, await pruef.Abstimmungen.CountAsync());
        }

        private static async Task<TestDb> BefuellteDbAsync()
        {
            var db = new TestDb();
            using var ctx = db.NewContext();
            ctx.Fraktionen.Add(new Fraktion { Name = "CDU/CSU" });
            ctx.Personen.AddRange(
                new Person { Id = 1, Vorname = "Friedrich", Nachname = "Merz", Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21 } } },
                new Person { Id = 2, Vorname = "Olaf", Nachname = "Scholz",
                    Wahlperioden = { new PersonWahlperiode { Wahlperiode = 21, Fraktion = new Fraktion { Name = "SPD" } } } });
            await ctx.SaveChangesAsync();
            return db;
        }

        private static async Task<bool> ImportiereAsync(TestDb db, byte[] xlsx, AbstimmungsLink? link = null, FakeDip? dip = null)
        {
            using var ctx = db.NewContext();
            var dienst = new AbstimmungImportService(new FakeListe(xlsx), dip ?? new FakeDip(), ctx, TestFactory.Logger<AbstimmungImportService>());
            return await dienst.ImportAsync(link ?? Link);
        }

        private static PersonDto Dto(int id, string vorname, string nachname, string? titel, string fraktion = "SPD") =>
            new(id.ToString(), vorname, nachname, titel, new List<string> { fraktion }, null, null);

        // Aufbau wie die echte Datei von bundestag.de
        private static byte[] Xlsx(params (string Fraktion, string Name, string Vorname, string Stimme)[] zeilen)
        {
            using var mappe = new XLWorkbook();
            var blatt = mappe.AddWorksheet("Tabelle1");
            var kopf = new[] { "Wahlperiode", "Sitzungnr", "Abstimmnr", "Fraktion/Gruppe", "Name", "Vorname", "Titel",
                "ja", "nein", "Enthaltung", "ungültig", "nichtabgegeben", "Bezeichnung", "Bemerkung" };
            for (var s = 0; s < kopf.Length; s++)
                blatt.Cell(1, s + 1).Value = kopf[s];

            for (var i = 0; i < zeilen.Length; i++)
            {
                var (fraktion, name, vorname, stimme) = zeilen[i];
                var zeile = blatt.Row(i + 2);
                zeile.Cell("A").Value = 21;
                zeile.Cell("B").Value = 102;
                zeile.Cell("C").Value = 4;
                zeile.Cell("D").Value = fraktion;
                zeile.Cell("E").Value = name;
                zeile.Cell("F").Value = vorname;
                zeile.Cell("H").Value = stimme == "ja" ? 1 : 0;
                zeile.Cell("I").Value = stimme == "nein" ? 1 : 0;
                zeile.Cell("J").Value = stimme == "enthaltung" ? 1 : 0;
                zeile.Cell("K").Value = stimme == "ungueltig" ? 1 : 0;
                zeile.Cell("L").Value = stimme == "" ? 1 : 0;
            }

            using var ziel = new MemoryStream();
            mappe.SaveAs(ziel);
            return ziel.ToArray();
        }

        // Namenssuche wie f.person: liefert alle Personen mit diesem Nachnamen
        private sealed class FakeDip(params PersonDto[] personen) : IDipApiClient
        {
            public List<string> Suchen { get; } = new();

            public IAsyncEnumerable<PersonDto> GetPersonenAsync(int wahlperiode, CancellationToken ct = default) =>
                throw new NotSupportedException();

            public IAsyncEnumerable<VorgangDto> GetVorgaengeAsync(int wahlperiode, CancellationToken ct = default) =>
                throw new NotSupportedException();

            public IAsyncEnumerable<VorgangspositionDto> GetVorgangspositionenAsync(int wahlperiode, CancellationToken ct = default) =>
                throw new NotSupportedException();

            public IAsyncEnumerable<PersonDto> SuchePersonenAsync(string name, CancellationToken ct = default)
            {
                Suchen.Add(name);
                return personen.Where(p => p.Nachname == name).AlsAsync();
            }
        }

        private sealed class FakeListe(byte[] xlsx) : IAbstimmungsListeClient
        {
            public int Downloads { get; private set; }

            public IAsyncEnumerable<AbstimmungsLink> GetAbstimmungenAsync(CancellationToken ct = default) =>
                throw new NotSupportedException();

            public Task<byte[]> LadeTabelleAsync(string xlsxUrl, CancellationToken ct = default)
            {
                Downloads++;
                return Task.FromResult(xlsx);
            }
        }
    }
}

using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure.Bundestag;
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
                ("SPD", "Mützenich", "Rolf", "ja")));

            using var pruef = db.NewContext();
            Assert.Equal(1, await pruef.Stimmen.CountAsync());
        }

        [Fact]
        public async Task Zweiter_Import_derselben_Datei_laedt_nichts_herunter()
        {
            using var db = await BefuellteDbAsync();
            await ImportiereAsync(db, Xlsx(("SPD", "Scholz", "Olaf", "ja")));

            var client = new FakeListe(Xlsx(("SPD", "Scholz", "Olaf", "ja")));
            using var ctx = db.NewContext();
            var neu = await new AbstimmungImportService(client, ctx, TestFactory.Logger<AbstimmungImportService>()).ImportAsync(Link);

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

        private static async Task<bool> ImportiereAsync(TestDb db, byte[] xlsx, AbstimmungsLink? link = null)
        {
            using var ctx = db.NewContext();
            var dienst = new AbstimmungImportService(new FakeListe(xlsx), ctx, TestFactory.Logger<AbstimmungImportService>());
            return await dienst.ImportAsync(link ?? Link);
        }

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

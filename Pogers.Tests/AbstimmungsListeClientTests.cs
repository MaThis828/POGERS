using Pogers.Infrastructure.Bundestag;

namespace Pogers.Tests
{
    public class AbstimmungsListeClientTests
    {
        [Fact]
        public void Liest_Datum_Titel_und_XLSX_nur_aus_der_Tabellenansicht()
        {
            var (zeilen, links) = AbstimmungsListeClient.LiesSeite(Seite(
                Zeile("15. Oktober 2026", "Änderung des Brennstoffemissionshandelsgesetzes", "20261015_3_xls.xlsx"),
                Zeile("1. Juli 2026", "Bundeswehreinsatz im Roten Meer", "20260701_1_xls.xlsx")));

            Assert.Equal(2, zeilen);
            Assert.Equal(2, links.Count);
            Assert.Equal(new DateOnly(2026, 10, 15), links[0].Datum);
            Assert.Equal("Änderung des Brennstoffemissionshandelsgesetzes", links[0].Titel);
            Assert.EndsWith("20261015_3_xls.xlsx", links[0].XlsxUrl);
            Assert.Equal(new DateOnly(2026, 7, 1), links[1].Datum);
        }

        [Fact]
        public void Ueberspringt_Eintraege_ohne_XLSX()
        {
            var (zeilen, links) = AbstimmungsListeClient.LiesSeite(Seite(Zeile("28. Januar 2016", "Alt", xlsx: null)));

            Assert.Equal(1, zeilen);
            Assert.Empty(links);
        }

        [Fact]
        public async Task Blaettert_bis_zur_ersten_Seite_ohne_XLSX()
        {
            var handler = new FakeHttpMessageHandler()
                .RespondWithHtml(Seite(Zeile("15. Oktober 2026", "Neu", "a_xls.xlsx")))
                .RespondWithHtml(Seite(Zeile("11. Juni 2026", "Mitte", "b_xls.xlsx")))
                .RespondWithHtml(Seite(Zeile("28. Januar 2016", "Alt", xlsx: null)));

            var links = await new AbstimmungsListeClient(handler.CreateClient()).GetAbstimmungenAsync().ToListAsync();

            Assert.Equal(new[] { "Neu", "Mitte" }, links.Select(l => l.Titel));
            Assert.Contains("offset=0", handler.AngefragteUrls[0]);
            Assert.Contains("offset=30", handler.AngefragteUrls[1]);
            Assert.Equal(3, handler.AngefragteUrls.Count);
        }

        [Fact]
        public async Task Leere_erste_Seite_wirft_statt_still_nichts_zu_importieren()
        {
            var handler = new FakeHttpMessageHandler().RespondWithHtml("<html><body>neues Layout</body></html>");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => new AbstimmungsListeClient(handler.CreateClient()).GetAbstimmungenAsync().ToListAsync());
        }

        private static string Seite(params string[] zeilen) =>
            $"""
            <template data-js-document-results="table">{string.Join("", zeilen)}</template>
            <template data-js-document-results="list">{string.Join("", zeilen)}</template>
            """;

        private static string Zeile(string datum, string titel, string? xlsx) =>
            $"""
            <tr class="e-table__row m-documents__tableRow">
              <td class="e-table__data">{datum}                </td>
              <td class="e-table__data"></td>
              <td class="e-table__data">
                <div class="e-linkListItem">
                  <a href="https://www.bundestag.de/resource/blob/1/x.pdf" class="e-linkListItem__anchor"><span><span>{titel}</span> </span></a>
                  {(xlsx is null ? "" : $"<ul><li class=\"e-linkListItem --additional\"><a href=\"https://www.bundestag.de/resource/blob/2/{xlsx}\" class=\"e-linkListItem__anchor\">XLSX-Version</a></li></ul>")}
                </div>
              </td>
            </tr>
            """;
    }
}

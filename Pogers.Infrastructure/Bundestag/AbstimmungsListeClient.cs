using System.Globalization;
using System.Runtime.CompilerServices;
using HtmlAgilityPack;
using Pogers.Core.WorkItems;

namespace Pogers.Infrastructure.Bundestag
{
    /// <summary>
    /// Liest die Liste, die bundestag.de/parlament/plenum/abstimmung/liste per AJAX nachlaedt
    /// </summary>
    public class AbstimmungsListeClient : IAbstimmungsListeClient
    {
        // 462112 ist die Id der Listenkomponente im CMS der Bundestagsseite
        public const string ListeUrl =
            "https://www.bundestag.de/ajax/filterlist/de/parlament/plenum/abstimmung/liste/462112-462112";

        private const int SeitenGroesse = 30;
        private static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

        private readonly HttpClient _http;

        public AbstimmungsListeClient(HttpClient http) => _http = http;

        public async IAsyncEnumerable<AbstimmungsLink> GetAbstimmungenAsync(
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            for (var offset = 0; ; offset += SeitenGroesse)
            {
                var html = await _http.GetStringAsync(
                    $"{ListeUrl}?limit={SeitenGroesse}&noFilterSet=true&offset={offset}", ct);
                var (zeilen, links) = LiesSeite(html);

                // Leere erste Seite heisst: die Bundestagsseite hat sich geaendert
                if (offset == 0 && links.Count == 0)
                    throw new InvalidOperationException(
                        $"Die Abstimmungsliste von bundestag.de enthielt keine Eintraege. Hat sich {ListeUrl} geaendert?");

                foreach (var link in links)
                    yield return link;

                // Aeltere Abstimmungen gibt es nur als PDF, danach kommt nichts mehr
                if (zeilen == 0 || links.Count == 0)
                    yield break;
            }
        }

        public Task<byte[]> LadeTabelleAsync(string xlsxUrl, CancellationToken ct = default) =>
            _http.GetByteArrayAsync(xlsxUrl, ct);

        /// <summary>
        /// Anzahl der Tabellenzeilen und die Eintraege mit XLSX
        /// </summary>
        public static (int Zeilen, IReadOnlyList<AbstimmungsLink> Links) LiesSeite(string html)
        {
            var dokument = new HtmlDocument();
            dokument.LoadHtml(html);

            // Die Seite liefert dieselben Eintraege zweimal, als Tabelle und als Liste
            var zeilen = dokument.DocumentNode.SelectNodes(
                "//template[@data-js-document-results='table']//tr");
            if (zeilen is null)
                return (0, Array.Empty<AbstimmungsLink>());

            var links = new List<AbstimmungsLink>();
            foreach (var zeile in zeilen)
            {
                var zellen = zeile.SelectNodes("./td");
                var xlsx = zeile.SelectSingleNode(".//a[contains(@href, '.xlsx')]")?.GetAttributeValue("href", null);
                var titel = zeile.SelectSingleNode(".//a[contains(@class, 'e-linkListItem__anchor')]/span");
                if (zellen is null || string.IsNullOrWhiteSpace(xlsx) || titel is null)
                    continue;

                if (!DateOnly.TryParseExact(Text(zellen[0]), "d. MMMM yyyy", Deutsch, DateTimeStyles.None, out var datum))
                    continue;

                links.Add(new AbstimmungsLink(datum, Text(titel), xlsx));
            }

            return (zeilen.Count, links);
        }

        private static string Text(HtmlNode knoten) =>
            HtmlEntity.DeEntitize(knoten.InnerText).Replace(' ', ' ').Trim();
    }
}

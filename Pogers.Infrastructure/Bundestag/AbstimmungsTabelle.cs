using ClosedXML.Excel;
using Pogers.Core.Entities;

namespace Pogers.Infrastructure.Bundestag
{
    /// <summary>
    /// Eine Zeile der Abstimmungs-XLSX: wer wie gestimmt hat
    /// </summary>
    public record StimmZeile(
        int Wahlperiode, int Sitzungsnr, int Abstimmnr,
        string Fraktion, string Nachname, string Vorname, VoteResult Ergebnis);

    /// <summary>
    /// Liest die XLSX einer namentlichen Abstimmung.
    /// Spalten: A Wahlperiode, B Sitzung, C Nummer, D Fraktion, E Name, F Vorname, H-L ja/nein/Enthaltung/ungueltig/nicht abgegeben
    /// </summary>
    public static class AbstimmungsTabelle
    {
        public static IReadOnlyList<StimmZeile> Lies(Stream xlsx)
        {
            using var mappe = new XLWorkbook(xlsx);

            return mappe.Worksheets.First().RowsUsed()
                .Skip(1)
                .Where(z => !z.Cell("E").IsEmpty())
                .Select(z => new StimmZeile(
                    z.Cell("A").GetValue<int>(),
                    z.Cell("B").GetValue<int>(),
                    z.Cell("C").GetValue<int>(),
                    z.Cell("D").GetString().Trim(),
                    z.Cell("E").GetString().Trim(),
                    z.Cell("F").GetString().Trim(),
                    LiesErgebnis(z)))
                .ToList();
        }

        private static VoteResult LiesErgebnis(IXLRow zeile)
        {
            if (Gesetzt(zeile, "H")) return VoteResult.Ja;
            if (Gesetzt(zeile, "I")) return VoteResult.Nein;
            if (Gesetzt(zeile, "J")) return VoteResult.Enthaltung;
            if (Gesetzt(zeile, "K")) return VoteResult.Ungueltig;
            return VoteResult.NichtAbgegeben;
        }

        private static bool Gesetzt(IXLRow zeile, string spalte) => zeile.Cell(spalte).GetString().Trim() == "1";
    }
}

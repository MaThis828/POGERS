using System.Text.RegularExpressions;

namespace Pogers.Core.Matching
{
    /// <summary>
    /// Ja-, Nein- und Enthaltungsstimmen einer Abstimmung
    /// </summary>
    public record Abstimmungsergebnis(int Ja, int Nein, int Enthaltung)
    {
        // Genau drei Zahlen, "425:132:53:3" ist eine geheime Wahl mit vier
        private static readonly Regex DreiZahlen = new(@"(?<![\d:])(\d+):(\d+):(\d+)(?![\d:])", RegexOptions.Compiled);

        /// <summary>
        /// Aus der DIP-Bemerkung wie "434:128:0" oder "Artikel 11, 12, 434:128:0"
        /// </summary>
        public static Abstimmungsergebnis? Lies(string? bemerkung)
        {
            var treffer = DreiZahlen.Match(bemerkung ?? string.Empty);
            if (!treffer.Success)
                return null;

            return new Abstimmungsergebnis(
                int.Parse(treffer.Groups[1].Value), int.Parse(treffer.Groups[2].Value), int.Parse(treffer.Groups[3].Value));
        }

        public int Abstand(Abstimmungsergebnis anderes) =>
            Math.Abs(Ja - anderes.Ja) + Math.Abs(Nein - anderes.Nein) + Math.Abs(Enthaltung - anderes.Enthaltung);
    }
}

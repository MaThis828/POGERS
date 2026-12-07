using System.Text;

namespace Pogers.Core.Matching
{
    /// <summary>
    /// Kurze, URL-taugliche Form eines Fraktionsnamens, z. B. "gruene" fuer die Gruenen
    /// </summary>
    public static class FraktionKurzform
    {
        private static readonly Dictionary<string, string> Bekannt = new(StringComparer.OrdinalIgnoreCase)
        {
            ["CDU/CSU"] = "cdu",
            ["SPD"] = "spd",
            ["AfD"] = "afd",
            ["BÜNDNIS 90/DIE GRÜNEN"] = "gruene",
            ["DIE LINKE"] = "linke",
            ["DIE LINKE."] = "linke",
            ["fraktionslos"] = "fraktionslos"
        };

        public static string Von(string name) =>
            Bekannt.TryGetValue(name.Trim(), out var kurz) ? kurz : AlsUrlTeil(name);

        /// <summary>Gleicher Name ohne Beachtung der Grossschreibung oder gleiche Kurzform</summary>
        public static bool Passt(string name, string eingabe)
        {
            var gesucht = eingabe.Trim();
            return name.Equals(gesucht, StringComparison.OrdinalIgnoreCase)
                || Von(name).Equals(gesucht, StringComparison.OrdinalIgnoreCase);
        }

        // Kleinbuchstaben, Umlaute ausgeschrieben, alles andere wird zu einem Bindestrich
        private static string AlsUrlTeil(string name)
        {
            var text = name.ToLowerInvariant()
                .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");

            var ergebnis = new StringBuilder();
            foreach (var zeichen in text)
            {
                if (char.IsAsciiLetterOrDigit(zeichen))
                    ergebnis.Append(zeichen);
                else if (ergebnis.Length > 0 && ergebnis[^1] != '-')
                    ergebnis.Append('-');
            }

            return ergebnis.ToString().TrimEnd('-');
        }
    }
}

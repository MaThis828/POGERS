using System.Globalization;
using System.Text.RegularExpressions;

namespace Pogers.Core.Matching
{
    /// <summary>
    /// Ordnet einer Abstimmung ihren DIP-Vorgang zu. Tag und Ergebnis grenzen die Kandidaten ein,
    /// dann entscheidet der Titel und erst zuletzt das naechstliegende Ergebnis.
    /// </summary>
    public static class VorgangVerknuepfung
    {
        private const double Schwelle = 0.3;

        // Sonst waeren zwei fast gleichlautende Entschliessungsantraege nicht unterscheidbar
        private const double Mindestabstand = 0.05;

        // Eigene Zaehlung weicht leicht ab, z. B. wenn einzelne Abgeordnete nicht zugeordnet wurden
        private const int ErgebnisToleranz = 10;

        private const int MindestStamm = 7;

        private static readonly Regex Worttrenner = new(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);

        /// <summary>
        /// Anteil der Woerter des kuerzeren Titels, die auch im laengeren vorkommen.
        /// Nicht Jaccard, weil die DIP-Titel viel laenger sind als die von abgeordnetenwatch.
        /// </summary>
        public static double Titelaehnlichkeit(string a, string b)
        {
            var woerterA = Woerter(a);
            var woerterB = Woerter(b);
            if (woerterA.Count == 0 || woerterB.Count == 0)
                return 0.0;

            var (klein, gross) = woerterA.Count <= woerterB.Count ? (woerterA, woerterB) : (woerterB, woerterA);
            return (double)klein.Count(w => gross.Any(g => GleicherStamm(w, g))) / klein.Count;
        }

        /// <summary>
        /// Id des Vorgangs oder null, wenn er nicht sicher bestimmbar ist
        /// </summary>
        public static int? FindeVorgangId(int wahlperiode, DateOnly datum, string titel,
            IReadOnlyList<AbstimmungsPosition> positionen, Abstimmungsergebnis? ergebnis = null)
        {
            var inSitzung = AmTag(wahlperiode, datum, positionen).ToList();

            if (ergebnis is not null)
            {
                var passend = inSitzung
                    .Where(p => p.Ergebnis is not null && p.Ergebnis.Abstand(ergebnis) <= ErgebnisToleranz)
                    .ToList();
                if (passend.Count > 0)
                {
                    // Oppositionsantraege haben oft fast gleiche Ergebnisse, darum zuerst der Titel
                    var nachTitel = WaehleNachTitel(titel, passend, 0.0);
                    if (nachTitel is not null)
                        return nachTitel;

                    var kleinster = passend.Min(p => p.Ergebnis!.Abstand(ergebnis));
                    var naechste = passend.Where(p => p.Ergebnis!.Abstand(ergebnis) == kleinster).Select(p => p.VorgangId).Distinct().ToList();
                    return naechste.Count == 1 ? naechste[0] : null;
                }

                // Ein bekanntes, aber abweichendes Ergebnis ist ein anderer Beschluss
                inSitzung = inSitzung.Where(p => p.Ergebnis is null).ToList();
            }

            return WaehleNachTitel(titel, inSitzung, Schwelle);
        }

        /// <summary>
        /// Plenarsitzung an diesem Tag oder null, wenn die DIP keine oder mehrere kennt
        /// </summary>
        public static int? SitzungAm(int wahlperiode, DateOnly datum, IReadOnlyList<AbstimmungsPosition> positionen)
        {
            var sitzungen = AmTag(wahlperiode, datum, positionen).Select(p => p.Sitzungsnr).Distinct().ToList();
            return sitzungen.Count == 1 ? sitzungen[0] : null;
        }

        /// <summary>
        /// Sitzung aus einer Plenarprotokoll-Fundstelle wie "21/90". Drucksachen des Bundesrats fallen raus.
        /// </summary>
        public static int? LiesSitzungsnummer(string? dokumentnummer, int wahlperiode)
        {
            var teile = dokumentnummer?.Split('/');
            if (teile is not { Length: 2 })
                return null;

            if (!int.TryParse(teile[0], NumberStyles.None, CultureInfo.InvariantCulture, out var wp) || wp != wahlperiode)
                return null;

            return int.TryParse(teile[1], NumberStyles.None, CultureInfo.InvariantCulture, out var sitzung) ? sitzung : null;
        }

        private static IEnumerable<AbstimmungsPosition> AmTag(
            int wahlperiode, DateOnly datum, IEnumerable<AbstimmungsPosition> positionen) =>
            positionen.Where(p => p.Wahlperiode == wahlperiode && p.Datum == datum);

        private static int? WaehleNachTitel(string titel, IEnumerable<AbstimmungsPosition> positionen, double schwelle)
        {
            var kandidaten = positionen.GroupBy(p => p.VorgangId).Select(g => g.First()).ToList();
            if (kandidaten.Count == 0)
                return null;
            if (kandidaten.Count == 1)
                return kandidaten[0].VorgangId;

            var bewertet = kandidaten
                .Select(k => (k.VorgangId, Wert: Titelaehnlichkeit(titel, k.Titel)))
                .OrderByDescending(x => x.Wert)
                .ToList();

            if (bewertet[0].Wert <= 0 || bewertet[0].Wert < schwelle || bewertet[0].Wert - bewertet[1].Wert < Mindestabstand)
                return null;

            return bewertet[0].VorgangId;
        }

        // "Immobilienverkaeufen" und "Immobilienveraeusserungen", "Bekaempfung" und "bekaempfen"
        private static bool GleicherStamm(string a, string b)
        {
            if (a == b)
                return true;

            var gemeinsam = 0;
            while (gemeinsam < a.Length && gemeinsam < b.Length && a[gemeinsam] == b[gemeinsam])
                gemeinsam++;

            return gemeinsam >= MindestStamm && gemeinsam >= 0.6 * Math.Min(a.Length, b.Length);
        }

        // Kurze Fuellwoerter ("der", "zur") kommen in fast jedem Titel vor
        private static HashSet<string> Woerter(string titel) =>
            Worttrenner.Split(titel.ToLowerInvariant()).Where(w => w.Length >= 4).ToHashSet();
    }
}

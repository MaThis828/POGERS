using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Pogers.Core.Matching
{
    /// <summary>
    /// Ordnet Namen von abgeordnetenwatch und aus der DIP-Personensuche den importierten Abgeordneten zu.
    /// Beide Quellen schreiben Namen und Fraktionen unterschiedlich.
    /// </summary>
    public class PersonenMatcher
    {
        // Klammerzusatz wie "Heil (Peine)" oder "SPD (Bundestag 2025 - 2029)"
        private static readonly Regex Ortszusatz = new(@"\s*\([^)]*\)\s*$", RegexOptions.Compiled);

        // Bleibt erhalten, damit aus ae/oe/ue nicht a/o/u wird
        private const char Trema = '̈';

        // Kurzformen, normalisiert
        private static readonly Dictionary<string, string> FraktionsKurzform = new()
        {
            [Normalisiere("BÜ90/GR")] = Normalisiere("BÜNDNIS 90/DIE GRÜNEN")
        };

        // "von Storch" bei abgeordnetenwatch, "Storch" in der DIP
        private static readonly HashSet<string> Namenszusaetze = new() { "von", "vom", "zu", "zum", "van", "de", "der", "den", "dos", "da", "di" };

        // Spitzname in Anfuehrungszeichen, z. B. bei Michael Arndt
        private static readonly Regex Spitzname = new("[„“\"][^„“”\"]*[“”\"]", RegexOptions.Compiled);

        private readonly ILookup<(string Nachname, string Vorname), PersonKandidat> _index;
        private readonly ILookup<(string Nachname, string Vorname), PersonKandidat> _kernIndex;

        public PersonenMatcher(IEnumerable<PersonKandidat> kandidaten)
        {
            var liste = kandidaten.ToList();
            _index = liste.ToLookup(k => (Normalisiere(k.Nachname), Normalisiere(k.Vorname)));
            _kernIndex = liste.ToLookup(k => (KernNachname(k.Nachname), KernVorname(k.Vorname)));
        }

        /// <summary>
        /// "Heil (Peine)" wird "Heil"
        /// </summary>
        public static string OhneOrtszusatz(string name) => Ortszusatz.Replace(name.Trim(), string.Empty).Trim();

        /// <summary>
        /// Ohne Ortszusatz, kleingeschrieben, ohne Diakritika ausser dem Trema ("Özoğuz" wird "özoguz")
        /// </summary>
        public static string Normalisiere(string name)
        {
            var zerlegt = OhneOrtszusatz(name).Normalize(NormalizationForm.FormD);

            var aufgebaut = new StringBuilder(zerlegt.Length);
            foreach (var zeichen in zerlegt)
            {
                var kategorie = CharUnicodeInfo.GetUnicodeCategory(zeichen);

                // Format-Zeichen wie das weiche Trennzeichen in den Fraktionen von abgeordnetenwatch
                if (kategorie == UnicodeCategory.Format)
                    continue;
                if (kategorie != UnicodeCategory.NonSpacingMark || zeichen == Trema)
                    aufgebaut.Append(zeichen);
            }

            var ergebnis = Regex.Replace(aufgebaut.ToString(), @"\s+", " ");
            return ergebnis.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        /// <summary>
        /// Fraktion in vergleichbarer Form, Kurzformen wie "BÜ90/GR" werden aufgeloest
        /// </summary>
        public static string NormalisiereFraktion(string fraktion)
        {
            var normalisiert = Normalisiere(fraktion);
            return FraktionsKurzform.GetValueOrDefault(normalisiert, normalisiert);
        }

        /// <summary>
        /// Id des Abgeordneten oder null, wenn er nicht eindeutig bestimmbar ist
        /// </summary>
        public int? FindePersonId(string nachname, string vorname, string? fraktion)
        {
            var treffer = _index[(Normalisiere(nachname), Normalisiere(vorname))].ToList();

            // Erst wenn der volle Name nicht passt, z. B. "von Storch" oder "Alexis L."
            if (treffer.Count == 0)
                treffer = _kernIndex[(KernNachname(nachname), KernVorname(vorname))].ToList();

            // Doppelname, den die DIP nur mit dem letzten Teil fuehrt
            if (treffer.Count == 0 && LetzterTeil(nachname) is { } letzter)
                treffer = _kernIndex[(letzter, KernVorname(vorname))].ToList();

            if (treffer.Count == 0)
                return null;
            if (treffer.Count == 1)
                return treffer[0].PersonId;

            if (!string.IsNullOrWhiteSpace(fraktion))
            {
                var gesucht = NormalisiereFraktion(fraktion);
                var passend = treffer
                    .Where(k => k.Fraktion is not null && NormalisiereFraktion(k.Fraktion) == gesucht)
                    .ToList();
                if (passend.Count == 1)
                    return passend[0].PersonId;
            }

            // Hoechstens eine Fraktion: dieselbe Person mit mehreren DIP-Ids, die kleinste gewinnt
            var fraktionen = treffer
                .Where(k => k.Fraktion is not null)
                .Select(k => NormalisiereFraktion(k.Fraktion!))
                .Distinct()
                .Count();

            // Sonst verschiedene Personen: lieber keine Stimme als eine falsche
            return fraktionen <= 1 ? treffer.Min(k => k.PersonId) : null;
        }

        // Ohne Namenszusaetze wie "von" oder "de"
        private static string KernNachname(string nachname)
        {
            var teile = Vereinfache(nachname).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            while (teile.Count > 1 && Namenszusaetze.Contains(teile[0]))
                teile.RemoveAt(0);
            return string.Join(' ', teile);
        }

        // Nur der erste Vorname: "Johann David" und "Johann", "Vanessa-Kim" und "Vanessa"
        private static string KernVorname(string vorname) =>
            Vereinfache(Spitzname.Replace(vorname, " "))
                .Split(new[] { ' ', '-', '.' }, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault() ?? string.Empty;

        private static string? LetzterTeil(string nachname)
        {
            var teile = KernNachname(nachname).Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            return teile.Length > 1 ? teile[^1] : null;
        }

        // Umlaute wie in der DIP ausgeschrieben, Eszett wird ss, das tuerkische i ohne Punkt wird i
        private static string Vereinfache(string name) =>
            Normalisiere(name)
                .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue")
                .Replace("ß", "ss").Replace('ı', 'i');
    }
}

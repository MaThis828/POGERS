using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Core.Services;
using Pogers.Core.WorkItems;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Liest Abstimmungen und Stimmen. Die Fraktion einer Stimme ist die zum Zeitpunkt der Abstimmung,
    /// fehlt sie, gilt die der Wahlperiode.
    /// </summary>
    public class AbstimmungQueryService : IAbstimmungQueryService
    {
        private readonly PogersDbContext _db;

        public AbstimmungQueryService(PogersDbContext db) => _db = db;

        public async Task<IReadOnlyList<AbstimmungListItem>> GetAbstimmungenAsync(int wahlperiode, CancellationToken ct = default)
        {
            var zeilen = await _db.Abstimmungen
                .AsNoTracking()
                .Where(a => a.Wahlperiode == wahlperiode)
                .OrderByDescending(a => a.Datum)
                .ThenByDescending(a => a.Id)
                .Select(a => new
                {
                    a.Id, a.Datum, a.Titel, a.Wahlperiode, a.Sitzungsnr, a.Themen, a.Angenommen,
                    Ja = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Ja),
                    Nein = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Nein),
                    Enthaltung = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Enthaltung),
                    Ungueltig = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Ungueltig),
                    NichtAbgegeben = a.Stimmen.Count(s => s.Ergebnis == VoteResult.NichtAbgegeben)
                })
                .ToListAsync(ct);

            return zeilen
                .Select(a => new AbstimmungListItem(a.Id, a.Datum, a.Titel, a.Wahlperiode, a.Sitzungsnr, Themen(a.Themen),
                    a.Angenommen, a.Ja, a.Nein, a.Enthaltung, a.Ungueltig, a.NichtAbgegeben))
                .ToList();
        }

        public async Task<AbstimmungDetail?> GetAbstimmungAsync(int id, CancellationToken ct = default)
        {
            var abstimmung = await _db.Abstimmungen
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    a.Id, a.Datum, a.Titel, a.Wahlperiode, a.Sitzungsnr, a.QuelleUrl, a.Erklaerung, a.Themen, a.Angenommen,
                    Vorgang = a.Vorgang == null ? null : new { a.Vorgang.Id, a.Vorgang.Titel }
                })
                .SingleOrDefaultAsync(ct);
            if (abstimmung is null)
                return null;

            var stimmen = await _db.Stimmen
                .AsNoTracking()
                .Where(s => s.AbstimmungId == id)
                .OrderBy(s => s.Person.Nachname)
                .ThenBy(s => s.Person.Vorname)
                .Select(s => new StimmeItem(
                    s.PersonId,
                    s.Person.Vorname,
                    s.Person.Nachname,
                    s.Fraktion != null
                        ? s.Fraktion.Name
                        : s.Person.Wahlperioden.Where(pw => pw.Wahlperiode == s.Abstimmung.Wahlperiode).Select(pw => pw.Fraktion!.Name).FirstOrDefault(),
                    s.Ergebnis))
                .ToListAsync(ct);

            var jeFraktion = stimmen
                .Where(s => s.Fraktion is not null)
                .GroupBy(s => s.Fraktion!)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new FraktionsErgebnis(g.Key,
                    g.Count(s => s.Ergebnis == VoteResult.Ja),
                    g.Count(s => s.Ergebnis == VoteResult.Nein),
                    g.Count(s => s.Ergebnis == VoteResult.Enthaltung),
                    g.Count(s => s.Ergebnis == VoteResult.Ungueltig),
                    g.Count(s => s.Ergebnis == VoteResult.NichtAbgegeben)))
                .ToList();

            return new AbstimmungDetail(abstimmung.Id, abstimmung.Datum, abstimmung.Titel, abstimmung.Wahlperiode, abstimmung.Sitzungsnr,
                abstimmung.QuelleUrl, abstimmung.Erklaerung, Themen(abstimmung.Themen), abstimmung.Angenommen,
                abstimmung.Vorgang is null ? null : new VorgangVerweis(abstimmung.Vorgang.Id, abstimmung.Vorgang.Titel, DipUrl(abstimmung.Vorgang.Id)),
                jeFraktion, stimmen);
        }

        public async Task<IReadOnlyList<PersonStimmeItem>?> GetStimmenVonPersonAsync(
            int personId, int wahlperiode, CancellationToken ct = default)
        {
            if (!await _db.Personen.AnyAsync(p => p.Id == personId, ct))
                return null;

            var eigene = await _db.Stimmen
                .AsNoTracking()
                .Where(s => s.PersonId == personId && s.Abstimmung.Wahlperiode == wahlperiode)
                .OrderByDescending(s => s.Abstimmung.Datum)
                .ThenByDescending(s => s.AbstimmungId)
                .Select(s => new
                {
                    s.AbstimmungId, s.Abstimmung.Datum, s.Abstimmung.Titel, s.Ergebnis,
                    FraktionId = s.FraktionId ?? s.Person.Wahlperioden.Where(pw => pw.Wahlperiode == wahlperiode).Select(pw => pw.FraktionId).FirstOrDefault(),
                })
                .ToListAsync(ct);
            if (eigene.Count == 0)
                return Array.Empty<PersonStimmeItem>();

            var fraktionen = await _db.Fraktionen.AsNoTracking().ToDictionaryAsync(f => f.Id, f => f.Name, ct);

            // Abgegebene Stimmen je Abstimmung und Fraktion, einmal fuer alle Abstimmungen der Person
            var abstimmungIds = eigene.Select(e => e.AbstimmungId).ToList();
            var verteilung = await _db.Stimmen
                .AsNoTracking()
                .Where(s => abstimmungIds.Contains(s.AbstimmungId)
                    && (s.Ergebnis == VoteResult.Ja || s.Ergebnis == VoteResult.Nein || s.Ergebnis == VoteResult.Enthaltung))
                .Select(s => new
                {
                    s.AbstimmungId,
                    FraktionId = s.FraktionId ?? s.Person.Wahlperioden.Where(pw => pw.Wahlperiode == wahlperiode).Select(pw => pw.FraktionId).FirstOrDefault(),
                    s.Ergebnis
                })
                .GroupBy(s => new { s.AbstimmungId, s.FraktionId, s.Ergebnis })
                .Select(g => new { g.Key.AbstimmungId, g.Key.FraktionId, g.Key.Ergebnis, Anzahl = g.Count() })
                .ToListAsync(ct);

            var mehrheiten = verteilung
                .GroupBy(v => (v.AbstimmungId, v.FraktionId))
                .ToDictionary(g => g.Key, g => Mehrheit(g.Select(v => (v.Ergebnis, v.Anzahl))));

            return eigene
                .Select(e =>
                {
                    var fraktion = e.FraktionId is { } fid ? fraktionen.GetValueOrDefault(fid) : null;
                    var mehrheit = fraktion is null || IstFraktionslos(fraktion)
                        ? null
                        : mehrheiten.GetValueOrDefault((e.AbstimmungId, e.FraktionId));
                    var abgegeben = e.Ergebnis is VoteResult.Ja or VoteResult.Nein or VoteResult.Enthaltung;
                    return new PersonStimmeItem(e.AbstimmungId, e.Datum, e.Titel, e.Ergebnis, fraktion, mehrheit,
                        abgegeben && mehrheit is not null && e.Ergebnis != mehrheit);
                })
                .ToList();
        }

        // Die DIP leitet ueber die Id weiter, der Titel im Pfad ist beliebig
        public static string DipUrl(int vorgangId) => $"https://dip.bundestag.de/vorgang/-/{vorgangId}";

        // Eindeutig haeufigstes Ergebnis, bei Gleichstand keins
        private static VoteResult? Mehrheit(IEnumerable<(VoteResult Ergebnis, int Anzahl)> anteile)
        {
            var sortiert = anteile.OrderByDescending(a => a.Anzahl).ToList();
            if (sortiert.Count == 0 || (sortiert.Count > 1 && sortiert[0].Anzahl == sortiert[1].Anzahl))
                return null;
            return sortiert[0].Ergebnis;
        }

        private static bool IstFraktionslos(string fraktion) =>
            fraktion.Equals("fraktionslos", StringComparison.OrdinalIgnoreCase);

        private static IReadOnlyList<string> Themen(string? themen) =>
            string.IsNullOrWhiteSpace(themen)
                ? Array.Empty<string>()
                : themen.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}

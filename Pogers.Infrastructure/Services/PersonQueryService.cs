using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Core.Matching;
using Pogers.Core.Services;
using Pogers.Core.WorkItems;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Liest die Abgeordneten einer Wahlperiode, eine Person mit Kennzahlen und die Fraktionen
    /// </summary>
    public class PersonQueryService : IPersonQueryService
    {
        private readonly PogersDbContext _db;
        private readonly IAbstimmungQueryService _abstimmungen;

        public PersonQueryService(PogersDbContext db, IAbstimmungQueryService abstimmungen)
        {
            _db = db;
            _abstimmungen = abstimmungen;
        }

        public async Task<IReadOnlyList<PersonListItem>> GetPersonenAsync(
            int wahlperiode, string? fraktion, CancellationToken ct = default)
        {
            // Ausgangspunkt ist die Mitgliedschaft, dort haengt die Fraktion je Wahlperiode
            var abfrage = Abgeordnete(wahlperiode);

            // Name oder Kurzform, z. B. "gruene"; wenige Fraktionen, darum im Speicher aufgeloest
            if (!string.IsNullOrWhiteSpace(fraktion))
            {
                var namen = (await _db.Fraktionen.Select(f => f.Name).ToListAsync(ct))
                    .Where(name => FraktionKurzform.Passt(name, fraktion))
                    .ToList();
                abfrage = abfrage.Where(pw => namen.Contains(pw.Fraktion!.Name));
            }

            return await abfrage
                .OrderBy(pw => pw.Person.Nachname)
                .ThenBy(pw => pw.Person.Vorname)
                .Select(pw => new PersonListItem(
                    pw.Person.Id,
                    pw.Person.Vorname,
                    pw.Person.Nachname,
                    pw.Person.Titel,
                    pw.Fraktion!.Name))
                .ToListAsync(ct);
        }

        public async Task<PersonDetail?> GetPersonAsync(int id, int wahlperiode, CancellationToken ct = default)
        {
            var person = await _db.Personen
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    p.Id, p.Vorname, p.Nachname, p.Titel,
                    Fraktion = p.Wahlperioden.Where(pw => pw.Wahlperiode == wahlperiode).Select(pw => pw.Fraktion!.Name).FirstOrDefault()
                })
                .SingleOrDefaultAsync(ct);
            if (person is null)
                return null;

            // Dieselbe Mehrheit wie in der Liste der Stimmen, damit Kopf und Liste zusammenpassen
            var stimmen = await _abstimmungen.GetStimmenVonPersonAsync(id, wahlperiode, ct) ?? Array.Empty<PersonStimmeItem>();
            var teilgenommen = stimmen.Count(s => s.Ergebnis != VoteResult.NichtAbgegeben);

            return new PersonDetail(person.Id, person.Vorname, person.Nachname, person.Titel, person.Fraktion,
                stimmen.Count, teilgenommen, stimmen.Count == 0 ? null : Anteil(teilgenommen, stimmen.Count),
                stimmen.Count(s => s.Abweichend),
                stimmen.Count(s => s.Ergebnis == VoteResult.Ja),
                stimmen.Count(s => s.Ergebnis == VoteResult.Nein),
                stimmen.Count(s => s.Ergebnis == VoteResult.Enthaltung));
        }

        public async Task<IReadOnlyList<FraktionItem>> GetFraktionenAsync(int wahlperiode, CancellationToken ct = default)
        {
            // Mitglieder: gleiche Grundlage wie die Personenliste, damit die Zahl zum gefilterten Ergebnis passt
            var mitglieder = await Abgeordnete(wahlperiode)
                .GroupBy(pw => pw.Fraktion!.Name)
                .Select(g => new { Name = g.Key, Anzahl = g.Count() })
                .ToDictionaryAsync(g => g.Name, g => g.Anzahl, ct);

            // Sitze: Stimmen der juengsten Abstimmung, jede Stimme mit der Fraktion zu diesem Zeitpunkt
            var juengste = await _db.Abstimmungen
                .Where(a => a.Wahlperiode == wahlperiode)
                .OrderByDescending(a => a.Datum)
                .ThenByDescending(a => a.Id)
                .Select(a => (int?)a.Id)
                .FirstOrDefaultAsync(ct);
            var sitze = juengste is { } id && await _abstimmungen.GetAbstimmungAsync(id, ct) is { } abstimmung
                ? abstimmung.ErgebnisJeFraktion.ToDictionary(
                    f => f.Fraktion, f => f.Ja + f.Nein + f.Enthaltung + f.Ungueltig + f.NichtAbgegeben)
                : new Dictionary<string, int>();

            return mitglieder.Keys.Union(sitze.Keys)
                .Select(name => new FraktionItem(name, FraktionKurzform.Von(name),
                    mitglieder.GetValueOrDefault(name), sitze.GetValueOrDefault(name)))
                .OrderByDescending(f => f.Sitze)
                .ThenByDescending(f => f.Mitglieder)
                .ThenBy(f => f.Name, StringComparer.Ordinal)
                .ToList();
        }

        // Nur mit Fraktion: ohne sind es Bundesratsmitglieder oder Regierungsrollen.
        // Nur mit Mandat: die DIP fuehrt manche Abgeordnete mit Regierungsamt unter einer zweiten Id,
        // dieser Eintrag hat kein Mandat bei abgeordnetenwatch und keine Stimmen.
        private IQueryable<PersonWahlperiode> Abgeordnete(int wahlperiode) =>
            _db.PersonWahlperioden
                .AsNoTracking()
                .Where(pw => pw.Wahlperiode == wahlperiode
                    && pw.Fraktion != null
                    && pw.AbgeordnetenwatchMandatId != null);

        /// <returns>Prozent mit einer Nachkommastelle</returns>
        public static double Anteil(int teil, int gesamt) => Math.Round(100.0 * teil / gesamt, 1);
    }
}

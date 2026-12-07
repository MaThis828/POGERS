using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pogers.Core.Entities;
using Pogers.Core.Matching;
using Pogers.Core.Services;
using Pogers.Infrastructure.Abgeordnetenwatch;
using Pogers.Infrastructure.Dip;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Importiert neue namentliche Abstimmungen von abgeordnetenwatch. Mandate werden einmal per Name
    /// den DIP-Personen zugeordnet, danach nur noch ueber die gespeicherte Mandats-Id.
    /// </summary>
    public class AbstimmungImportService : IAbstimmungImportService
    {
        private static readonly Dictionary<string, VoteResult> Ergebnisse = new()
        {
            ["yes"] = VoteResult.Ja,
            ["no"] = VoteResult.Nein,
            ["abstain"] = VoteResult.Enthaltung,
            ["no_show"] = VoteResult.NichtAbgegeben
        };

        private readonly IAbgeordnetenwatchClient _aw;
        private readonly IDipApiClient _dip;
        private readonly PogersDbContext _db;
        private readonly ILogger<AbstimmungImportService> _logger;

        public AbstimmungImportService(
            IAbgeordnetenwatchClient aw, IDipApiClient dip, PogersDbContext db, ILogger<AbstimmungImportService> logger)
        {
            _aw = aw;
            _dip = dip;
            _db = db;
            _logger = logger;
        }

        public async Task<int> ImportAsync(int wahlperiode, CancellationToken ct = default)
        {
            var bekannt = (await _db.Abstimmungen.Select(a => a.AbgeordnetenwatchId).ToListAsync(ct)).ToHashSet();
            var neue = (await _aw.GetAbstimmungenAsync(wahlperiode, ct))
                .Where(a => !bekannt.Contains(a.Id))
                .OrderBy(a => a.FieldPollDate)
                .ToList();
            if (neue.Count == 0)
            {
                _logger.LogInformation("Keine neuen Abstimmungen bei abgeordnetenwatch.");
                return 0;
            }

            var lauf = new Lauf(
                wahlperiode,
                await _db.PersonWahlperioden
                    .Include(pw => pw.Person)
                    .Include(pw => pw.Fraktion)
                    .Where(pw => pw.Wahlperiode == wahlperiode)
                    .ToDictionaryAsync(pw => pw.PersonId, ct),
                await _db.Fraktionen.ToListAsync(ct));

            // Gespeichert wird je Abstimmung, ein Abbruch verliert also nur die laufende
            foreach (var dto in neue)
            {
                await ImportiereAsync(dto, lauf, ct);
                await _db.SaveChangesAsync(ct);
            }

            _logger.LogInformation("{Anzahl} neue Abstimmungen von abgeordnetenwatch importiert.", neue.Count);
            return neue.Count;
        }

        // Die Api liefert ihre eigene Adresse, die Seite fuer Besucher liegt unter www
        public static string? FuerBesucher(string? url) =>
            url?.Replace("https://api.abgeordnetenwatch.de/", "https://www.abgeordnetenwatch.de/", StringComparison.OrdinalIgnoreCase);

        private async Task ImportiereAsync(AbstimmungDto dto, Lauf lauf, CancellationToken ct)
        {
            var abstimmung = new Abstimmung
            {
                AbgeordnetenwatchId = dto.Id,
                Wahlperiode = lauf.Wahlperiode,
                Titel = dto.Label,
                Datum = dto.FieldPollDate,
                Themen = dto.FieldTopics is { Count: > 0 } themen ? string.Join(", ", themen.Select(t => t.Label)) : null,
                Erklaerung = dto.FieldIntro,
                Angenommen = dto.FieldAccepted,
                QuelleUrl = FuerBesucher(dto.AbgeordnetenwatchUrl)
            };
            _db.Abstimmungen.Add(abstimmung);

            var stimmen = await _aw.GetStimmenAsync(dto.Id, ct);
            await OrdneMandateZuAsync(stimmen.Where(s => s.Mandate is not null).Select(s => s.Mandate!.Id), lauf, ct);

            var abgestimmt = new HashSet<int>();
            var ohneZuordnung = 0;
            foreach (var stimme in stimmen)
            {
                if (!Ergebnisse.TryGetValue(stimme.Vote, out var ergebnis))
                {
                    _logger.LogWarning("Unbekannter Stimmwert {Wert} in Abstimmung {Id}.", stimme.Vote, dto.Id);
                    continue;
                }
                if (stimme.Mandate is null || !lauf.Zuordnung.TryGetValue(stimme.Mandate.Id, out var personId) || !abgestimmt.Add(personId))
                {
                    ohneZuordnung++;
                    continue;
                }

                var fraktion = FindeOderLegeFraktionAn(stimme.Fraction?.Label, lauf.Fraktionen);
                abstimmung.Stimmen.Add(new Stimme { PersonId = personId, Ergebnis = ergebnis, Fraktion = fraktion });

                // Z. B. Merz: DIP nennt keine Fraktion, abgeordnetenwatch schon
                lauf.Mitglieder[personId].Fraktion ??= fraktion;
            }

            _logger.LogInformation("Abstimmung {Datum} \"{Titel}\": {Stimmen} Stimmen, {OhneZuordnung} ohne Zuordnung.",
                abstimmung.Datum, abstimmung.Titel, abstimmung.Stimmen.Count, ohneZuordnung);
        }

        private async Task OrdneMandateZuAsync(IEnumerable<int> mandatIds, Lauf lauf, CancellationToken ct)
        {
            var unbekannt = mandatIds.Where(id => !lauf.Zuordnung.ContainsKey(id) && !lauf.NichtZuordenbar.Contains(id)).Distinct().ToList();
            if (unbekannt.Count == 0)
                return;

            // Im Lauf nur einmal nachfragen, auch wenn es nicht klappt
            lauf.NichtZuordenbar.UnionWith(unbekannt);

            var mandate = await _aw.GetMandateAsync(unbekannt, ct);
            var politiker = (await _aw.GetPolitikerAsync(mandate.Select(m => m.Politician.Id).Distinct().ToList(), ct))
                .ToDictionary(p => p.Id);

            foreach (var mandat in mandate)
            {
                if (!politiker.TryGetValue(mandat.Politician.Id, out var person))
                    continue;

                var fraktion = mandat.FractionMembership?
                    .OrderByDescending(m => m.ValidUntil ?? DateOnly.MaxValue)
                    .FirstOrDefault()?.Fraction.Label;
                var matcher = new PersonenMatcher(lauf.Mitglieder.Values.Select(pw =>
                    new PersonKandidat(pw.PersonId, pw.Person.Vorname, pw.Person.Nachname, pw.Fraktion?.Name)));
                var personId = matcher.FindePersonId(person.LastName, person.FirstName, fraktion)
                    ?? await SchlageInDipNachAsync(person, fraktion, lauf, ct);

                if (personId is null)
                {
                    _logger.LogWarning("Keine eindeutige Person fuer {Vorname} {Nachname} (Mandat {Mandat}).",
                        person.FirstName, person.LastName, mandat.Id);
                    continue;
                }

                var mitglied = lauf.Mitglieder[personId.Value];
                if (mitglied.AbgeordnetenwatchMandatId is { } vorhanden && vorhanden != mandat.Id)
                {
                    _logger.LogWarning("{Vorname} {Nachname} hat schon Mandat {Vorhanden}, Mandat {Mandat} wird nicht zugeordnet.",
                        person.FirstName, person.LastName, vorhanden, mandat.Id);
                    continue;
                }

                mitglied.AbgeordnetenwatchMandatId = mandat.Id;
                lauf.Zuordnung[mandat.Id] = personId.Value;
                lauf.NichtZuordenbar.Remove(mandat.Id);
            }
        }

        // Z. B. Muetzenich: in der DIP ohne aktuelle Wahlperiode, darum fehlt er im Personenimport
        private async Task<int?> SchlageInDipNachAsync(PolitikerDto politiker, string? fraktion, Lauf lauf, CancellationToken ct)
        {
            if (lauf.DipNichtErreichbar)
                return null;

            var gefunden = new List<PersonDto>();
            try
            {
                await foreach (var treffer in _dip.SuchePersonenAsync(PersonenMatcher.OhneOrtszusatz(politiker.LastName), ct))
                    gefunden.Add(treffer);
            }
            catch (Exception fehler) when (fehler is DipApiException or HttpRequestException)
            {
                // Die Stimmen der anderen sind trotzdem gueltig, die DIP wird in diesem Lauf nicht mehr gefragt
                _logger.LogWarning("DIP-Nachschlagen fuer {Nachname} fehlgeschlagen: {Fehler}", politiker.LastName, fehler.Message);
                lauf.DipNichtErreichbar = true;
                return null;
            }

            var kandidaten = gefunden
                .Where(d => int.TryParse(d.Id, out _))
                .ToDictionary(d => int.Parse(d.Id));
            var personId = new PersonenMatcher(kandidaten.Select(k => new PersonKandidat(k.Key, k.Value.Vorname, k.Value.Nachname,
                    PersonImportService.LiesFraktion(k.Value, lauf.Wahlperiode))))
                .FindePersonId(politiker.LastName, politiker.FirstName, fraktion);
            if (personId is null || lauf.Mitglieder.ContainsKey(personId.Value))
                return personId;

            var dto = kandidaten[personId.Value];
            var person = await _db.Personen.FindAsync(new object[] { personId.Value }, ct);
            if (person is null)
            {
                person = new Person
                {
                    Id = personId.Value,
                    Vorname = dto.Vorname,
                    Nachname = dto.Nachname,
                    Titel = PersonImportService.LiesAkademischenTitel(dto)
                };
                _db.Personen.Add(person);
            }

            var mitgliedschaft = new PersonWahlperiode { Wahlperiode = lauf.Wahlperiode, Person = person, PersonId = person.Id };
            person.Wahlperioden.Add(mitgliedschaft);
            lauf.Mitglieder[person.Id] = mitgliedschaft;

            _logger.LogInformation("{Vorname} {Nachname} aus der DIP nachgetragen (Id {Id}).", person.Vorname, person.Nachname, person.Id);
            return person.Id;
        }

        // "SPD (Bundestag 2025 - 2029)" wird "SPD", vorhandene Schreibweisen wie "DIE LINKE" bleiben
        private Fraktion? FindeOderLegeFraktionAn(string? label, List<Fraktion> fraktionen)
        {
            if (string.IsNullOrWhiteSpace(label))
                return null;

            var gesucht = PersonenMatcher.NormalisiereFraktion(label);
            var fraktion = fraktionen.FirstOrDefault(f => PersonenMatcher.NormalisiereFraktion(f.Name) == gesucht);
            if (fraktion is null)
            {
                fraktion = new Fraktion { Name = PersonenMatcher.OhneOrtszusatz(label).Replace("­", "") };
                fraktionen.Add(fraktion);
                _db.Fraktionen.Add(fraktion);
            }
            return fraktion;
        }

        private sealed record Lauf(int Wahlperiode, Dictionary<int, PersonWahlperiode> Mitglieder, List<Fraktion> Fraktionen)
        {
            public Dictionary<int, int> Zuordnung { get; } = Mitglieder.Values
                .Where(pw => pw.AbgeordnetenwatchMandatId is not null)
                .ToDictionary(pw => pw.AbgeordnetenwatchMandatId!.Value, pw => pw.PersonId);

            public HashSet<int> NichtZuordenbar { get; } = new();

            public bool DipNichtErreichbar { get; set; }
        }
    }
}

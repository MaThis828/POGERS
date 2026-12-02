using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pogers.Core.Entities;
using Pogers.Core.Matching;
using Pogers.Core.Services;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure.Bundestag;
using Pogers.Infrastructure.Dip;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Laedt die XLSX einer namentlichen Abstimmung und speichert sie mit allen zuordenbaren Stimmen
    /// </summary>
    public class AbstimmungImportService : IAbstimmungImportService
    {
        private readonly IAbstimmungsListeClient _client;
        private readonly IDipApiClient _dip;
        private readonly PogersDbContext _db;
        private readonly ILogger<AbstimmungImportService> _logger;

        public AbstimmungImportService(
            IAbstimmungsListeClient client, IDipApiClient dip, PogersDbContext db, ILogger<AbstimmungImportService> logger)
        {
            _client = client;
            _dip = dip;
            _db = db;
            _logger = logger;
        }

        public async Task<bool> ImportAsync(AbstimmungsLink link, CancellationToken ct = default)
        {
            // Spart den Download bei schon importierten Abstimmungen
            if (await _db.Abstimmungen.AnyAsync(a => a.QuelleUrl == link.XlsxUrl, ct))
                return false;

            using var datei = new MemoryStream(await _client.LadeTabelleAsync(link.XlsxUrl, ct));
            var zeilen = AbstimmungsTabelle.Lies(datei);
            if (zeilen.Count == 0)
            {
                _logger.LogWarning("Abstimmung {Url} enthaelt keine Stimmen.", link.XlsxUrl);
                return false;
            }

            // Wahlperiode, Sitzung und Nummer stehen nur in der Datei
            var kopf = zeilen[0];
            if (await _db.Abstimmungen.AnyAsync(a => a.Wahlperiode == kopf.Wahlperiode
                    && a.Sitzungsnr == kopf.Sitzungsnr && a.Abstimmnr == kopf.Abstimmnr, ct))
                return false;

            var abstimmung = new Abstimmung
            {
                Wahlperiode = kopf.Wahlperiode,
                Sitzungsnr = kopf.Sitzungsnr,
                Abstimmnr = kopf.Abstimmnr,
                Titel = link.Titel,
                Datum = link.Datum,
                QuelleUrl = link.XlsxUrl
            };
            _db.Abstimmungen.Add(abstimmung);

            var mitglieder = await _db.PersonWahlperioden
                .Include(pw => pw.Person)
                .Include(pw => pw.Fraktion)
                .Where(pw => pw.Wahlperiode == kopf.Wahlperiode)
                .ToDictionaryAsync(pw => pw.PersonId, ct);
            var matcher = new PersonenMatcher(mitglieder.Values.Select(pw =>
                new PersonKandidat(pw.PersonId, pw.Person.Vorname, pw.Person.Nachname, pw.Fraktion?.Name)));
            var fraktionen = await _db.Fraktionen.ToListAsync(ct);

            var abgestimmt = new HashSet<int>();
            var ohneZuordnung = 0;

            foreach (var zeile in zeilen)
            {
                var personId = matcher.FindePersonId(zeile.Nachname, zeile.Vorname, zeile.Fraktion)
                    ?? await SchlageInDipNachAsync(zeile, mitglieder, ct);
                if (personId is null || !abgestimmt.Add(personId.Value))
                {
                    _logger.LogWarning("Keine eindeutige Person fuer {Vorname} {Nachname} ({Fraktion}).",
                        zeile.Vorname, zeile.Nachname, zeile.Fraktion);
                    ohneZuordnung++;
                    continue;
                }

                abstimmung.Stimmen.Add(new Stimme { PersonId = personId.Value, Ergebnis = zeile.Ergebnis });
                TrageFehlendeFraktionNach(mitglieder[personId.Value], zeile.Fraktion, fraktionen);
            }

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Abstimmung {Wahlperiode}/{Sitzung}/{Nummer} \"{Titel}\": {Stimmen} Stimmen, {OhneZuordnung} ohne Zuordnung.",
                abstimmung.Wahlperiode, abstimmung.Sitzungsnr, abstimmung.Abstimmnr, abstimmung.Titel,
                abstimmung.Stimmen.Count, ohneZuordnung);

            return true;
        }

        // Z. B. Muetzenich: in der DIP ohne aktuelle Wahlperiode, darum fehlt er im Personenimport
        private async Task<int?> SchlageInDipNachAsync(
            StimmZeile zeile, Dictionary<int, PersonWahlperiode> mitglieder, CancellationToken ct)
        {
            var gefunden = new List<PersonDto>();
            await foreach (var treffer in _dip.SuchePersonenAsync(PersonenMatcher.OhneOrtszusatz(zeile.Nachname), ct))
                gefunden.Add(treffer);

            var kandidaten = gefunden
                .Where(d => int.TryParse(d.Id, out _))
                .ToDictionary(d => int.Parse(d.Id));
            var personId = new PersonenMatcher(kandidaten.Select(k => new PersonKandidat(k.Key, k.Value.Vorname, k.Value.Nachname,
                    PersonImportService.LiesFraktion(k.Value, zeile.Wahlperiode))))
                .FindePersonId(zeile.Nachname, zeile.Vorname, zeile.Fraktion);
            if (personId is null || mitglieder.ContainsKey(personId.Value))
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

            var mitgliedschaft = new PersonWahlperiode { Wahlperiode = zeile.Wahlperiode, Person = person };
            person.Wahlperioden.Add(mitgliedschaft);
            mitglieder[person.Id] = mitgliedschaft;

            _logger.LogInformation("{Vorname} {Nachname} aus der DIP nachgetragen (Id {Id}).", person.Vorname, person.Nachname, person.Id);
            return person.Id;
        }

        // Z. B. Merz: DIP nennt keine Fraktion, die Abstimmungsliste schon
        private static void TrageFehlendeFraktionNach(
            PersonWahlperiode mitgliedschaft, string fraktion, List<Fraktion> fraktionen)
        {
            if (mitgliedschaft.Fraktion is not null || string.IsNullOrWhiteSpace(fraktion))
                return;

            // Nur bekannte Fraktionen, sonst entstuende "BÜ90/GR" neben "BÜNDNIS 90/DIE GRÜNEN"
            var gesucht = PersonenMatcher.NormalisiereFraktion(fraktion);
            mitgliedschaft.Fraktion = fraktionen.FirstOrDefault(f => PersonenMatcher.NormalisiereFraktion(f.Name) == gesucht);
        }
    }
}

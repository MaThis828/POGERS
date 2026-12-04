using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pogers.Core.Entities;
using Pogers.Core.Matching;
using Pogers.Core.Services;
using Pogers.Infrastructure.Dip;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Verknuepft Abstimmungen mit ihrem Vorgang ueber die Vorgangspositionen der Plenarprotokolle
    /// und traegt dabei die Sitzung nach
    /// </summary>
    public class VorgangZuordnungService : IVorgangZuordnungService
    {
        private readonly IDipApiClient _client;
        private readonly PogersDbContext _db;
        private readonly ILogger<VorgangZuordnungService> _logger;

        public VorgangZuordnungService(IDipApiClient client, PogersDbContext db, ILogger<VorgangZuordnungService> logger)
        {
            _client = client;
            _db = db;
            _logger = logger;
        }

        public async Task<int> VerknuepfeAsync(int wahlperiode, CancellationToken ct = default)
        {
            var offen = await _db.Abstimmungen
                .Where(a => a.Wahlperiode == wahlperiode && (a.VorgangId == null || a.Sitzungsnr == null))
                .Select(a => new
                {
                    Abstimmung = a,
                    Ja = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Ja),
                    Nein = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Nein),
                    Enthaltung = a.Stimmen.Count(s => s.Ergebnis == VoteResult.Enthaltung)
                })
                .ToListAsync(ct);
            if (offen.Count == 0)
                return 0;

            // Ab dem Vortag, weil Sitzungen ueber Mitternacht in der DIP am Sitzungstag stehen
            var ab = offen.Min(e => e.Abstimmung.Datum).AddDays(-1);
            var positionen = new List<AbstimmungsPosition>();
            await foreach (var dto in _client.GetVorgangspositionenAsync(wahlperiode, ab, ct))
            {
                var sitzung = VorgangVerknuepfung.LiesSitzungsnummer(dto.Fundstelle?.Dokumentnummer, wahlperiode);
                if (sitzung is null || dto.Fundstelle?.Datum is not { } datum || !int.TryParse(dto.VorgangId, out var vorgangId))
                    continue;

                foreach (var beschluss in dto.NamentlicheBeschluesse)
                    positionen.Add(new AbstimmungsPosition(vorgangId, wahlperiode, datum, sitzung.Value, dto.Titel,
                        Abstimmungsergebnis.Lies(beschluss.ErgebnisBemerkung), VorgangVerknuepfung.LiesDrucksachen(beschluss.Dokumentnummer)));
            }

            // Sonst scheitert der Fremdschluessel beim Speichern
            var bekannt = (await _db.Vorgaenge.Select(v => v.Id).ToListAsync(ct)).ToHashSet();

            var ohneVorgang = offen.Count(e => e.Abstimmung.VorgangId is null);
            var verknuepft = 0;
            foreach (var eintrag in offen)
            {
                var abstimmung = eintrag.Abstimmung;
                if (abstimmung.VorgangId is null)
                {
                    var ergebnis = eintrag.Ja + eintrag.Nein + eintrag.Enthaltung == 0
                        ? null
                        : new Abstimmungsergebnis(eintrag.Ja, eintrag.Nein, eintrag.Enthaltung);
                    var vorgangId = VorgangVerknuepfung.FindeVorgangId(abstimmung.Wahlperiode, abstimmung.Datum, abstimmung.Titel,
                        positionen, ergebnis, VorgangVerknuepfung.LiesDrucksachen(abstimmung.Erklaerung));

                    if (vorgangId is null)
                        _logger.LogWarning("Kein eindeutiger Vorgang fuer Abstimmung vom {Datum} \"{Titel}\".",
                            abstimmung.Datum, abstimmung.Titel);
                    else if (!bekannt.Contains(vorgangId.Value))
                        _logger.LogWarning("Vorgang {Id} fuer \"{Titel}\" ist nicht importiert.", vorgangId, abstimmung.Titel);
                    else
                    {
                        abstimmung.VorgangId = vorgangId;
                        verknuepft++;
                    }
                }

                // Nach der Verknuepfung, weil die Sitzung vom Vortag nur ueber den Vorgang sicher ist
                abstimmung.Sitzungsnr ??= VorgangVerknuepfung.SitzungAm(
                    abstimmung.Wahlperiode, abstimmung.Datum, positionen, abstimmung.VorgangId);
            }

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Vorgang-Verknuepfung Wahlperiode {Wahlperiode}: {Verknuepft} von {Offen} verknuepft, {Positionen} namentliche Positionen in der DIP.",
                wahlperiode, verknuepft, ohneVorgang, positionen.Count);

            return verknuepft;
        }
    }
}

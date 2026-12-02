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
                .Where(a => a.Wahlperiode == wahlperiode && a.VorgangId == null)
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

            var positionen = new List<AbstimmungsPosition>();
            await foreach (var dto in _client.GetVorgangspositionenAsync(wahlperiode, ct))
            {
                var sitzung = VorgangVerknuepfung.LiesSitzungsnummer(dto.Fundstelle?.Dokumentnummer, wahlperiode);
                if (sitzung is null || !int.TryParse(dto.VorgangId, out var vorgangId))
                    continue;

                foreach (var beschluss in dto.NamentlicheBeschluesse)
                    positionen.Add(new AbstimmungsPosition(vorgangId, wahlperiode, sitzung.Value, dto.Titel,
                        Abstimmungsergebnis.Lies(beschluss.ErgebnisBemerkung)));
            }

            // Sonst scheitert der Fremdschluessel beim Speichern
            var bekannt = (await _db.Vorgaenge.Select(v => v.Id).ToListAsync(ct)).ToHashSet();

            var verknuepft = 0;
            foreach (var eintrag in offen)
            {
                var abstimmung = eintrag.Abstimmung;
                var ergebnis = eintrag.Ja + eintrag.Nein + eintrag.Enthaltung == 0
                    ? null
                    : new Abstimmungsergebnis(eintrag.Ja, eintrag.Nein, eintrag.Enthaltung);
                var vorgangId = VorgangVerknuepfung.FindeVorgangId(
                    abstimmung.Wahlperiode, abstimmung.Sitzungsnr, abstimmung.Titel, positionen, ergebnis);
                if (vorgangId is null)
                {
                    _logger.LogWarning("Kein eindeutiger Vorgang fuer Abstimmung {Sitzung}/{Nummer} \"{Titel}\".",
                        abstimmung.Sitzungsnr, abstimmung.Abstimmnr, abstimmung.Titel);
                    continue;
                }
                if (!bekannt.Contains(vorgangId.Value))
                {
                    _logger.LogWarning("Vorgang {Id} fuer \"{Titel}\" ist nicht importiert.", vorgangId, abstimmung.Titel);
                    continue;
                }

                abstimmung.VorgangId = vorgangId;
                verknuepft++;
            }

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Vorgang-Verknuepfung Wahlperiode {Wahlperiode}: {Verknuepft} von {Offen} verknuepft, {Positionen} namentliche Positionen in der DIP.",
                wahlperiode, verknuepft, offen.Count, positionen.Count);

            return verknuepft;
        }
    }
}

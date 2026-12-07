using Microsoft.EntityFrameworkCore;
using Pogers.Core.Services;
using Pogers.Core.WorkItems;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Liest den Datenstand einer Wahlperiode
    /// </summary>
    public class StatusQueryService : IStatusQueryService
    {
        private readonly PogersDbContext _db;

        public StatusQueryService(PogersDbContext db) => _db = db;

        public async Task<Datenstand> GetDatenstandAsync(int wahlperiode, CancellationToken ct = default)
        {
            // Nach Id statt Ende, weil SQLite DateTimeOffset nicht sortieren kann
            var letzterImport = await _db.ImportLaeufe
                .AsNoTracking()
                .Where(l => l.Wahlperiode == wahlperiode && l.Erfolgreich)
                .OrderByDescending(l => l.Id)
                .Select(l => l.Ende)
                .FirstOrDefaultAsync(ct);

            var stimmen = _db.Stimmen.Where(s => s.Abstimmung.Wahlperiode == wahlperiode);

            return new Datenstand(
                letzterImport,
                await _db.Abstimmungen.CountAsync(a => a.Wahlperiode == wahlperiode, ct),
                await stimmen.CountAsync(ct),
                await stimmen.Select(s => s.PersonId).Distinct().CountAsync(ct));
        }
    }
}

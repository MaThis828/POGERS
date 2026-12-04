using Microsoft.EntityFrameworkCore;
using Pogers.Core.Entities;
using Pogers.Core.Services;

namespace Pogers.Infrastructure.Services
{
    /// <summary>
    /// Protokolliert die Laeufe des Workers in der Tabelle ImportLaeufe
    /// </summary>
    public class ImportLaufService : IImportLaufService
    {
        private readonly PogersDbContext _db;
        private readonly TimeProvider _uhr;

        public ImportLaufService(PogersDbContext db, TimeProvider uhr)
        {
            _db = db;
            _uhr = uhr;
        }

        public async Task<DateTimeOffset?> LetzterErfolgAsync(int wahlperiode, CancellationToken ct = default)
        {
            // Nach Id statt Beginn, weil SQLite DateTimeOffset nicht sortieren kann
            var letzter = await _db.ImportLaeufe
                .Where(l => l.Wahlperiode == wahlperiode && l.Erfolgreich)
                .OrderByDescending(l => l.Id)
                .FirstOrDefaultAsync(ct);

            return letzter?.Beginn;
        }

        public async Task<int> BeginneAsync(int wahlperiode, CancellationToken ct = default)
        {
            var lauf = new ImportLauf { Wahlperiode = wahlperiode, Beginn = _uhr.GetUtcNow() };
            _db.ImportLaeufe.Add(lauf);
            await _db.SaveChangesAsync(ct);
            return lauf.Id;
        }

        public async Task BeendeAsync(int id, bool erfolgreich, CancellationToken ct = default)
        {
            var lauf = await _db.ImportLaeufe.SingleAsync(l => l.Id == id, ct);
            lauf.Ende = _uhr.GetUtcNow();
            lauf.Erfolgreich = erfolgreich;
            await _db.SaveChangesAsync(ct);
        }
    }
}

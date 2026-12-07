using Pogers.Core.WorkItems;

namespace Pogers.Core.Services
{
    /// <summary>
    /// Datenstand fuer Startseite und Fusszeile
    /// </summary>
    public interface IStatusQueryService
    {
        Task<Datenstand> GetDatenstandAsync(int wahlperiode, CancellationToken ct = default);
    }
}

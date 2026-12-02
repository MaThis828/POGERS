namespace Pogers.Core.Services
{
    /// <summary>
    /// Verknuepft importierte Abstimmungen mit ihrem DIP-Vorgang
    /// </summary>
    public interface IVorgangZuordnungService
    {
        /// <returns>Anzahl der neu verknuepften Abstimmungen</returns>
        Task<int> VerknuepfeAsync(int wahlperiode, CancellationToken ct = default);
    }
}

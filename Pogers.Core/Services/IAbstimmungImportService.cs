namespace Pogers.Core.Services
{
    /// <summary>
    /// Importiert die namentlichen Abstimmungen einer Wahlperiode mit allen Stimmen
    /// </summary>
    public interface IAbstimmungImportService
    {
        /// <returns>Anzahl neu angelegter Abstimmungen</returns>
        Task<int> ImportAsync(int wahlperiode, CancellationToken ct = default);
    }
}

namespace Pogers.Core.Services
{
    /// <summary>
    /// Protokolliert die Laeufe des Workers
    /// </summary>
    public interface IImportLaufService
    {
        /// <returns>Beginn des juengsten erfolgreichen Laufs, null ohne einen</returns>
        Task<DateTimeOffset?> LetzterErfolgAsync(int wahlperiode, CancellationToken ct = default);

        /// <returns>Id des Laufs fuer <see cref="BeendeAsync"/></returns>
        Task<int> BeginneAsync(int wahlperiode, CancellationToken ct = default);

        Task BeendeAsync(int id, bool erfolgreich, CancellationToken ct = default);
    }
}

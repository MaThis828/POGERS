using Pogers.Core.WorkItems;

namespace Pogers.Infrastructure.Bundestag
{
    /// <summary>
    /// Zugriff auf die namentlichen Abstimmungen von bundestag.de. Nicht Teil der DIP-API.
    /// </summary>
    public interface IAbstimmungsListeClient
    {
        /// <summary>Neueste zuerst, nur Eintraege mit XLSX</summary>
        IAsyncEnumerable<AbstimmungsLink> GetAbstimmungenAsync(CancellationToken ct = default);

        Task<byte[]> LadeTabelleAsync(string xlsxUrl, CancellationToken ct = default);
    }
}

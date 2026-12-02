using Pogers.Core.WorkItems;
namespace Pogers.Core.Services
{
    /// <summary>
    /// Importiert eine namentliche Abstimmung mit allen Stimmen
    /// </summary>
    public interface IAbstimmungImportService
    {
        /// <returns>true, wenn sie neu angelegt wurde, false, wenn es sie schon gab</returns>
        Task<bool> ImportAsync(AbstimmungsLink link, CancellationToken ct = default);
    }
}

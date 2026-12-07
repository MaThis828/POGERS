using Pogers.Core.WorkItems;
namespace Pogers.Core.Services
{
    /// <summary>
    /// Zum Lesen der Personen Daten
    /// </summary>
    public interface IPersonQueryService
    {
        Task<IReadOnlyList<PersonListItem>> GetPersonenAsync(
            int wahlperiode, string? fraktion, CancellationToken ct = default);

        /// <returns>null, wenn es die Person nicht gibt</returns>
        Task<PersonDetail?> GetPersonAsync(int id, int wahlperiode, CancellationToken ct = default);

        /// <returns>Fraktionen der Wahlperiode, nach Sitzen, groesste zuerst</returns>
        Task<IReadOnlyList<FraktionItem>> GetFraktionenAsync(int wahlperiode, CancellationToken ct = default);
    }
}

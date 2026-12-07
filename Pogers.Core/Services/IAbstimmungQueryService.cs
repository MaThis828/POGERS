using Pogers.Core.WorkItems;

namespace Pogers.Core.Services
{
    /// <summary>
    /// Liest Abstimmungen und Stimmen fuer die Api
    /// </summary>
    public interface IAbstimmungQueryService
    {
        /// <returns>Neueste zuerst</returns>
        Task<IReadOnlyList<AbstimmungListItem>> GetAbstimmungenAsync(int wahlperiode, CancellationToken ct = default);

        /// <returns>null, wenn es die Abstimmung nicht gibt</returns>
        Task<AbstimmungDetail?> GetAbstimmungAsync(int id, CancellationToken ct = default);

        /// <returns>Neueste zuerst, null, wenn es die Person nicht gibt</returns>
        Task<IReadOnlyList<PersonStimmeItem>?> GetStimmenVonPersonAsync(int personId, int wahlperiode, CancellationToken ct = default);
    }
}

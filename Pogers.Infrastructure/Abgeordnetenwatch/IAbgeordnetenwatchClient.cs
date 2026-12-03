namespace Pogers.Infrastructure.Abgeordnetenwatch
{
    /// <summary>
    /// Lesender Zugriff auf die abgeordnetenwatch-API (CC0)
    /// </summary>
    public interface IAbgeordnetenwatchClient
    {
        Task<IReadOnlyList<AbstimmungDto>> GetAbstimmungenAsync(int wahlperiode, CancellationToken ct = default);

        Task<IReadOnlyList<StimmeDto>> GetStimmenAsync(int abstimmungId, CancellationToken ct = default);

        Task<IReadOnlyList<MandatDto>> GetMandateAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

        Task<IReadOnlyList<PolitikerDto>> GetPolitikerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    }
}

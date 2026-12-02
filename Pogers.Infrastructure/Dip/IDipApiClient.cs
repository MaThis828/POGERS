namespace Pogers.Infrastructure.Dip
{
    /// <summary>
    /// Zugriff auf die DIP-API. Liegt in Infrastructure, damit Core kein HTTP und JSON kennt.
    /// </summary>
    public interface IDipApiClient
    {
        IAsyncEnumerable<PersonDto> GetPersonenAsync(int wahlperiode, CancellationToken ct = default);

        IAsyncEnumerable<VorgangDto> GetVorgaengeAsync(int wahlperiode, CancellationToken ct = default);

        /// <summary>Schritte aller Vorgaenge, soweit sie in einem Plenarprotokoll stehen</summary>
        IAsyncEnumerable<VorgangspositionDto> GetVorgangspositionenAsync(int wahlperiode, CancellationToken ct = default);

        /// <summary>Alle Personen zu einem Namen, unabhaengig von der Wahlperiode</summary>
        IAsyncEnumerable<PersonDto> SuchePersonenAsync(string name, CancellationToken ct = default);
    }
}

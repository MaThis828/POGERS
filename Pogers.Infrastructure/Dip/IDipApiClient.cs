namespace Pogers.Infrastructure.Dip
{
    /// <summary>
    /// Zugriff auf die DIP-API. Liegt in Infrastructure, damit Core kein HTTP und JSON kennt.
    /// </summary>
    public interface IDipApiClient
    {
        IAsyncEnumerable<PersonDto> GetPersonenAsync(int wahlperiode, CancellationToken ct = default);

        /// <param name="geaendertSeit">Nur die seitdem in der DIP geaenderten, null fuer alle</param>
        IAsyncEnumerable<VorgangDto> GetVorgaengeAsync(int wahlperiode, DateTimeOffset? geaendertSeit = null, CancellationToken ct = default);

        /// <summary>Schritte aller Vorgaenge, soweit sie in einem Plenarprotokoll stehen</summary>
        /// <param name="ab">Nur aus Protokollen ab diesem Tag, null fuer alle</param>
        IAsyncEnumerable<VorgangspositionDto> GetVorgangspositionenAsync(int wahlperiode, DateOnly? ab = null, CancellationToken ct = default);

        /// <summary>Alle Personen zu einem Namen, unabhaengig von der Wahlperiode</summary>
        IAsyncEnumerable<PersonDto> SuchePersonenAsync(string name, CancellationToken ct = default);
    }
}

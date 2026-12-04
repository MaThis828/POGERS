using Pogers.Core.WorkItems;
namespace Pogers.Core.Services
{
    /// <summary>
    /// Importiert die Vorgaenge (Gesetzentwuerfe, Antraege, Anfragen) einer Wahlperiode
    /// </summary>
    public interface IVorgangImportService
    {
        /// <param name="geaendertSeit">Nur die seitdem geaenderten Vorgaenge, null fuer alle</param>
        Task<ImportBilanz> ImportAsync(int wahlperiode, DateTimeOffset? geaendertSeit = null, CancellationToken ct = default);
    }
}

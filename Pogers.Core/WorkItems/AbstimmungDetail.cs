using Pogers.Core.Entities;

namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Eine Abstimmung mit Ergebnis je Fraktion und allen Stimmen. Fraktion ist die zum Zeitpunkt der Abstimmung.
    /// </summary>
    public record AbstimmungDetail(
        int Id, DateOnly Datum, string Titel, int Wahlperiode, int? Sitzungsnr, string? QuelleUrl, string? Erklaerung,
        IReadOnlyList<string> Themen, bool? Angenommen, VorgangVerweis? Vorgang,
        IReadOnlyList<FraktionsErgebnis> ErgebnisJeFraktion, IReadOnlyList<StimmeItem> Stimmen);

    /// <param name="DipUrl">Seite des Vorgangs in der DIP</param>
    public record VorgangVerweis(int Id, string Titel, string DipUrl);

    public record FraktionsErgebnis(string Fraktion, int Ja, int Nein, int Enthaltung, int Ungueltig, int NichtAbgegeben);

    public record StimmeItem(int PersonId, string Vorname, string Nachname, string? Fraktion, VoteResult Ergebnis);
}

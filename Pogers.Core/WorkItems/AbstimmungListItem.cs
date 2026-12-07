namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Eine Abstimmung in der Liste, mit den Stimmen je Ergebnis
    /// </summary>
    public record AbstimmungListItem(
        int Id, DateOnly Datum, string Titel, int Wahlperiode, int? Sitzungsnr, IReadOnlyList<string> Themen, bool? Angenommen,
        int Ja, int Nein, int Enthaltung, int Ungueltig, int NichtAbgegeben);
}

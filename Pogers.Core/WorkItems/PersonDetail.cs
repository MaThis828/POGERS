namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Kopf der Personenseite: Stammdaten, aktuelle Fraktion und Kennzahlen zu den Abstimmungen der Wahlperiode.
    /// Abstimmungen zaehlt nur die, bei denen die Person Mitglied war.
    /// </summary>
    public record PersonDetail(
        int Id, string Vorname, string Nachname, string? Titel, string? Fraktion,
        int Abstimmungen, int Teilgenommen, double? AnwesenheitProzent, int Abweichungen, int Ja, int Nein, int Enthaltung);
}

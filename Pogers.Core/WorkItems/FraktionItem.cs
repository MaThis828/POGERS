namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Fraktion mit Kurzform fuer Urls, Mitgliedern in der Personenliste der Wahlperiode
    /// und Sitzen bei der juengsten Abstimmung
    /// </summary>
    public record FraktionItem(string Name, string Kurzform, int Mitglieder, int Sitze);
}

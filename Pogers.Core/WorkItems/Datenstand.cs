namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Wie aktuell und wie gross die Daten sind. LetzterImport ist das Ende des juengsten erfolgreichen Laufs.
    /// </summary>
    public record Datenstand(DateTimeOffset? LetzterImport, int Abstimmungen, int Stimmen, int Abgeordnete);
}

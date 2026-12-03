namespace Pogers.Infrastructure.Abgeordnetenwatch
{
    /// <summary>
    /// Einstellungen aus dem Abschnitt "Abgeordnetenwatch"
    /// </summary>
    public class AbgeordnetenwatchOptions
    {
        public string BaseUrl { get; set; } = "https://www.abgeordnetenwatch.de/api/v2";

        // Wahlperiode des Bundestags auf die parliament_period von abgeordnetenwatch
        public Dictionary<int, int> Perioden { get; set; } = new() { [21] = 161 };
    }
}

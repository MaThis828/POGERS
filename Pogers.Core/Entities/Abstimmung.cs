namespace Pogers.Core.Entities
{
    /// <summary>
    /// Namentliche Abstimmung, wie abgeordnetenwatch sie liefert
    /// </summary>
    public class Abstimmung
    {
        public int Id { get; set; }

        // Id der Abstimmung (poll) bei abgeordnetenwatch
        public int AbgeordnetenwatchId { get; set; }

        public int? VorgangId { get; set; }
        public Vorgang? Vorgang { get; set; }

        public int Wahlperiode { get; set; }

        // Kommt aus der DIP ueber das Datum, fehlt bis zur Verknuepfung
        public int? Sitzungsnr { get; set; }
        public string Titel { get; set; } = null!;

        // Kommagetrennt, z. B. "Arbeit, Finanzen"
        public string? Themen { get; set; }

        // HTML mit Links auf die Drucksachen
        public string? Erklaerung { get; set; }
        public bool? Angenommen { get; set; }
        public DateOnly Datum { get; set; }
        public string? QuelleUrl { get; set; }

        public List<Stimme> Stimmen { get; set; } = new();
    }
}

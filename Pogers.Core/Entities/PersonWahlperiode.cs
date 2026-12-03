namespace Pogers.Core.Entities
{
    /// <summary>
    /// Klasse PersonWahlperiode
    /// </summary>
    public class PersonWahlperiode
    {
        public int PersonId { get; set; }
        public Person Person { get; set; } = null!;

        public int Wahlperiode { get; set; }

        // Leer, wenn die DIP-API keine Fraktion nennt, z. B. bei Regierungsmitgliedern
        public int? FraktionId { get; set; }
        public Fraktion? Fraktion { get; set; }

        // Mandat bei abgeordnetenwatch, einmal per Name zugeordnet
        public int? AbgeordnetenwatchMandatId { get; set; }
    }
}

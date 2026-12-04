namespace Pogers.Core.Entities
{
    /// <summary>
    /// Ein Lauf des Workers. Der letzte erfolgreiche entscheidet, ob beim Start importiert wird und ab wann die DIP Aenderungen liefert.
    /// </summary>
    public class ImportLauf
    {
        public int Id { get; set; }
        public int Wahlperiode { get; set; }
        public DateTimeOffset Beginn { get; set; }

        /// <summary>null, solange der Lauf laeuft oder wenn er abgebrochen wurde</summary>
        public DateTimeOffset? Ende { get; set; }

        public bool Erfolgreich { get; set; }
    }
}

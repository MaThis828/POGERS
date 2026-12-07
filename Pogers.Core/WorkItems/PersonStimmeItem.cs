using Pogers.Core.Entities;

namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Wie eine Person bei einer Abstimmung gestimmt hat und wie die Mehrheit ihrer Fraktion.
    /// Fraktionsmehrheit ist null bei Gleichstand, ohne abgegebene Stimmen und fuer Fraktionslose.
    /// Abweichend nur, wenn die Person selbst abgestimmt hat und anders als die Mehrheit.
    /// </summary>
    public record PersonStimmeItem(
        int AbstimmungId, DateOnly Datum, string Titel, VoteResult Ergebnis, string? Fraktion, VoteResult? Fraktionsmehrheit,
        bool Abweichend);
}

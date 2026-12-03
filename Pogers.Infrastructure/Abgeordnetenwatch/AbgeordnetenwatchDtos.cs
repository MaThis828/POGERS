namespace Pogers.Infrastructure.Abgeordnetenwatch
{
    /// <summary>
    /// Eine Antwortseite der abgeordnetenwatch-API
    /// </summary>
    public record AwSeite<T>(List<T> Data, AwMeta Meta);

    /// <summary>
    /// Antwort beim Abruf einer einzelnen Entity
    /// </summary>
    public record AwEinzeln<T>(T Data);

    public record AwMeta(AwErgebnis Result);

    public record AwErgebnis(int Count, int Total);

    /// <summary>
    /// Verweis auf eine andere Entity, z. B. Mandat, Fraktion oder Thema
    /// </summary>
    public record AwVerweis(int Id, string Label);

    /// <summary>
    /// Namentliche Abstimmung (poll)
    /// </summary>
    public record AbstimmungDto(
        int Id,
        string Label,
        string? AbgeordnetenwatchUrl,
        bool? FieldAccepted,
        string? FieldIntro,
        DateOnly FieldPollDate,
        List<AwVerweis>? FieldTopics);

    /// <summary>
    /// Stimme eines Mandats: yes, no, abstain oder no_show, mit der Fraktion zum Zeitpunkt der Abstimmung
    /// </summary>
    public record StimmeDto(int Id, AwVerweis? Mandate, string Vote, AwVerweis? Fraction);

    /// <summary>
    /// Mandat eines Politikers in einer Wahlperiode
    /// </summary>
    public record MandatDto(int Id, AwVerweis Politician, List<FraktionsmitgliedschaftDto>? FractionMembership) : IAwEntity;

    public record FraktionsmitgliedschaftDto(AwVerweis Fraction, DateOnly? ValidFrom, DateOnly? ValidUntil);

    public record PolitikerDto(int Id, string FirstName, string LastName, string? FieldTitle) : IAwEntity;

    /// <summary>
    /// Entity, die sich ueber ihre Id einzeln abrufen laesst
    /// </summary>
    public interface IAwEntity
    {
        int Id { get; }
    }
}

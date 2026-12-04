using System.Text.Json.Serialization;

namespace Pogers.Infrastructure.Dip
{
    /// <summary>
    /// Ein Schritt eines Vorgangs, wie ihn die DIP-API unter /vorgangsposition liefert
    /// </summary>
    public record VorgangspositionDto(
        [property: JsonPropertyName("vorgang_id")] string? VorgangId,
        [property: JsonPropertyName("titel")] string Titel,
        [property: JsonPropertyName("fundstelle")] FundstelleDto? Fundstelle,
        [property: JsonPropertyName("beschlussfassung")] List<BeschlussfassungDto>? Beschlussfassung)
    {
        // Eine Position kann mehrere namentliche Beschluesse haben, z. B. Aenderungsantrag und Vorlage
        public IEnumerable<BeschlussfassungDto> NamentlicheBeschluesse =>
            Beschlussfassung?.Where(b => b.Abstimmungsart == "Namentliche Abstimmung") ?? Enumerable.Empty<BeschlussfassungDto>();
    }

    /// <summary>
    /// Bei Plenarprotokollen ist die Dokumentnummer "Wahlperiode/Sitzung", z. B. "21/90", das Datum der Sitzungstag
    /// </summary>
    public record FundstelleDto(
        [property: JsonPropertyName("dokumentnummer")] string? Dokumentnummer,
        [property: JsonPropertyName("datum")] DateOnly? Datum = null);

    /// <summary>
    /// Die Bemerkung enthaelt bei namentlichen Abstimmungen das Ergebnis, z. B. "434:128:0",
    /// die Dokumentnummer die beschlossenen Drucksachen, z. B. "21/3873, 21/8475"
    /// </summary>
    public record BeschlussfassungDto(
        [property: JsonPropertyName("abstimmungsart")] string? Abstimmungsart,
        [property: JsonPropertyName("abstimm_ergebnis_bemerkung")] string? ErgebnisBemerkung,
        [property: JsonPropertyName("dokumentnummer")] string? Dokumentnummer = null);
}

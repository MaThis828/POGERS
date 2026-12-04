namespace Pogers.Core.Matching
{
    /// <summary>
    /// Eine namentliche Abstimmung, wie die DIP sie als Vorgangsposition fuehrt
    /// </summary>
    public record AbstimmungsPosition(
        int VorgangId, int Wahlperiode, DateOnly Datum, int Sitzungsnr, string Titel, Abstimmungsergebnis? Ergebnis = null,
        IReadOnlySet<string>? Drucksachen = null);
}

namespace Pogers.Core.WorkItems
{
    /// <summary>
    /// Ein Eintrag der Liste namentlicher Abstimmungen auf bundestag.de mit Link auf die XLSX
    /// </summary>
    public record AbstimmungsLink(DateOnly Datum, string Titel, string XlsxUrl);
}

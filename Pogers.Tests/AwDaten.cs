namespace Pogers.Tests
{
    /// <summary>
    /// Testdaten im Format der abgeordnetenwatch-API, gekuerzt auf die gelesenen Felder
    /// </summary>
    public static class AwDaten
    {
        public static string Seite(params string[] daten) => SeiteVon(daten.Length, daten);

        public static string SeiteVon(int total, params string[] daten) =>
            $$"""
            {
              "meta": { "status": "ok", "result": { "count": {{daten.Length}}, "total": {{total}}, "range_start": 0, "range_end": 1000 } },
              "data": [{{string.Join(",", daten)}}]
            }
            """;

        public static string Abstimmung(int id, string titel, string datum = "2026-11-27", bool? angenommen = true,
            string thema = "Staat und Verwaltung") =>
            $$"""
            {
              "id": {{id}},
              "label": "{{titel}}",
              "abgeordnetenwatch_url": "https://api.abgeordnetenwatch.de/bundestag/21/abstimmungen/{{id}}",
              "field_accepted": {{(angenommen is null ? "null" : angenommen.Value ? "true" : "false")}},
              "field_intro": "<p>Erklaerung zu {{titel}}</p>",
              "field_poll_date": "{{datum}}",
              "field_topics": [ { "id": 24, "label": "{{thema}}" } ]
            }
            """;

        public static string Stimme(int id, int mandatId, string stimme, string? fraktion = "SPD") =>
            $$"""
            {
              "id": {{id}},
              "mandate": { "id": {{mandatId}}, "label": "Mandat {{mandatId}}" },
              "vote": "{{stimme}}",
              "fraction": {{(fraktion is null ? "null" : $"{{\"id\": 1, \"label\": \"{fraktion} (Bundestag 2025 - 2029)\"}}")}}
            }
            """;

        public static string Mandat(int id, int politikerId, string? fraktion) =>
            $$"""
            {
              "id": {{id}},
              "politician": { "id": {{politikerId}}, "label": "Politiker {{politikerId}}" },
              "end_date": null,
              "fraction_membership": [{{(fraktion is null ? "" :
                  $"{{\"fraction\": {{\"id\": 1, \"label\": \"{fraktion} (Bundestag 2025 - 2029)\"}}, \"valid_from\": \"2025-03-25\", \"valid_until\": null}}")}}]
            }
            """;

        public static string Politiker(int id, string vorname, string nachname, string? titel = null) =>
            $$"""
            {
              "id": {{id}},
              "first_name": "{{vorname}}",
              "last_name": "{{nachname}}",
              "field_title": {{(titel is null ? "null" : $"\"{titel}\"")}}
            }
            """;
    }
}

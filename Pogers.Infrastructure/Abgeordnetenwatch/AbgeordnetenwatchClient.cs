using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Pogers.Infrastructure.Abgeordnetenwatch
{
    /// <summary>
    /// Liest die abgeordnetenwatch-API mit grossen Seiten, damit es bei wenigen Anfragen bleibt
    /// </summary>
    public class AbgeordnetenwatchClient : IAbgeordnetenwatchClient
    {
        private const int Seitengroesse = 1000;

        // Haelt die URL kurz
        private const int IdsJeAnfrage = 100;

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        private readonly HttpClient _http;
        private readonly AbgeordnetenwatchOptions _optionen;

        public AbgeordnetenwatchClient(HttpClient http, IOptions<AbgeordnetenwatchOptions> optionen)
        {
            _http = http;
            _optionen = optionen.Value;
        }

        public Task<IReadOnlyList<AbstimmungDto>> GetAbstimmungenAsync(int wahlperiode, CancellationToken ct = default)
        {
            if (!_optionen.Perioden.TryGetValue(wahlperiode, out var periode))
                throw new InvalidOperationException(
                    $"Fuer Wahlperiode {wahlperiode} fehlt die Periode von abgeordnetenwatch unter Abgeordnetenwatch:Perioden.");

            return HoleAlleAsync<AbstimmungDto>($"polls?field_legislature={periode}", ct);
        }

        public Task<IReadOnlyList<StimmeDto>> GetStimmenAsync(int abstimmungId, CancellationToken ct = default) =>
            HoleAlleAsync<StimmeDto>($"votes?poll={abstimmungId}", ct);

        public Task<IReadOnlyList<MandatDto>> GetMandateAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
            HoleNachIdAsync<MandatDto>("candidacies-mandates", ids, ct);

        public Task<IReadOnlyList<PolitikerDto>> GetPolitikerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
            HoleNachIdAsync<PolitikerDto>("politicians", ids, ct);

        private async Task<IReadOnlyList<T>> HoleNachIdAsync<T>(string pfad, IReadOnlyCollection<int> ids, CancellationToken ct)
            where T : IAwEntity
        {
            var alle = new List<T>();
            foreach (var teil in ids.Chunk(IdsJeAnfrage))
                alle.AddRange(await HoleAlleAsync<T>($"{pfad}?id[in]={Uri.EscapeDataString($"[{string.Join(",", teil)}]")}", ct));

            // Beendete Mandate fehlen in der Liste, einzeln abgerufen gibt es sie
            foreach (var id in ids.Except(alle.Select(e => e.Id)).ToList())
            {
                try
                {
                    var einzeln = await _http.GetFromJsonAsync<AwEinzeln<T>>($"{_optionen.BaseUrl}/{pfad}/{id}", Json, ct);
                    if (einzeln is not null)
                        alle.Add(einzeln.Data);
                }
                catch (HttpRequestException fehler) when (fehler.StatusCode == HttpStatusCode.NotFound)
                {
                }
            }
            return alle;
        }

        private async Task<IReadOnlyList<T>> HoleAlleAsync<T>(string pfadUndFilter, CancellationToken ct)
        {
            var alle = new List<T>();

            while (true)
            {
                var url = $"{_optionen.BaseUrl}/{pfadUndFilter}&range_start={alle.Count}&range_end={Seitengroesse}";
                var seite = await _http.GetFromJsonAsync<AwSeite<T>>(url, Json, ct)
                    ?? throw new InvalidOperationException("abgeordnetenwatch lieferte eine leere Antwort.");

                alle.AddRange(seite.Data);
                if (seite.Data.Count == 0 || alle.Count >= seite.Meta.Result.Total)
                    return alle;
            }
        }
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;

namespace Pogers.Infrastructure.Dip
{
    /// <summary>
    /// Liest die DIP-API seitenweise ueber den Cursor
    /// </summary>
    public class DipApiClient : IDipApiClient
    {
        private readonly HttpClient _http;
        private readonly DipApiOptions _optionen;

        public DipApiClient(HttpClient http, IOptions<DipApiOptions> optionen)
        {
            _http = http;
            _optionen = optionen.Value;
        }

        public IAsyncEnumerable<PersonDto> GetPersonenAsync(int wahlperiode, CancellationToken ct = default) =>
            HoleAlleSeitenAsync<PersonDto>("person", $"f.wahlperiode={wahlperiode}", ct);

        public IAsyncEnumerable<VorgangDto> GetVorgaengeAsync(
            int wahlperiode, DateTimeOffset? geaendertSeit = null, CancellationToken ct = default) =>
            HoleAlleSeitenAsync<VorgangDto>("vorgang", $"f.wahlperiode={wahlperiode}" +
                (geaendertSeit is { } seit ? $"&f.aktualisiert.start={seit.UtcDateTime:yyyy-MM-ddTHH:mm:ss}Z" : ""), ct);

        public IAsyncEnumerable<VorgangspositionDto> GetVorgangspositionenAsync(
            int wahlperiode, DateOnly? ab = null, CancellationToken ct = default) =>
            HoleAlleSeitenAsync<VorgangspositionDto>("vorgangsposition", $"f.wahlperiode={wahlperiode}&f.dokumentart=Plenarprotokoll" +
                (ab is { } tag ? $"&f.datum.start={tag:yyyy-MM-dd}" : ""), ct);

        // Manche Abgeordnete fuehrt die DIP ohne aktuelle Wahlperiode
        public IAsyncEnumerable<PersonDto> SuchePersonenAsync(string name, CancellationToken ct = default) =>
            HoleAlleSeitenAsync<PersonDto>("person", $"f.person={Uri.EscapeDataString(name)}", ct);

        private async IAsyncEnumerable<T> HoleAlleSeitenAsync<T>(
            string pfad, string filter, [EnumeratorCancellation] CancellationToken ct)
        {
            string? cursor = null;

            while (true)
            {
                var url = $"{_optionen.BaseUrl}/{pfad}?{filter}" +
                          (cursor is null ? "" : $"&cursor={Uri.EscapeDataString(cursor)}");

                // Key im Header, damit er nicht in URL-Logs landet
                using var anfrage = new HttpRequestMessage(HttpMethod.Get, url);
                anfrage.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", _optionen.ApiKey);

                using var antwort = await _http.SendAsync(anfrage, ct);
                await WirfBeiFehlerAsync(antwort, ct);

                var seite = await antwort.Content
                    .ReadFromJsonAsync<DipPageResponse<T>>(cancellationToken: ct)
                    ?? throw new DipApiException("Die DIP-API lieferte eine leere Antwort.");

                foreach (var eintrag in seite.Documents)
                    yield return eintrag;

                // Auf der letzten Seite wiederholt die API den Cursor
                if (seite.Cursor is null || seite.Cursor == cursor || seite.Documents.Count == 0)
                    break;

                cursor = seite.Cursor;
            }
        }

        private static async Task WirfBeiFehlerAsync(HttpResponseMessage antwort, CancellationToken ct)
        {
            if (antwort.IsSuccessStatusCode)
                return;

            // Statt JSON kommt eine Rechenaufgabe fuer Browser, wenn zu viele Anfragen kamen
            if ((await antwort.Content.ReadAsStringAsync(ct)).Contains("Enodia", StringComparison.OrdinalIgnoreCase))
                throw new DipApiException(
                    "Der Bot-Schutz von bundestag.de blockiert automatisierte Anfragen. Nicht erneut versuchen, fruehestens morgen.");

            throw new DipApiException(antwort.StatusCode switch
            {
                HttpStatusCode.Unauthorized =>
                    "Die DIP-API hat den API-Key abgelehnt (401). Pruefen mit: " +
                    "dotnet user-secrets list --project Pogers.Worker",
                HttpStatusCode.TooManyRequests =>
                    "Die DIP-API hat wegen zu vieler Anfragen abgelehnt (429). Spaeter erneut versuchen.",
                _ =>
                    $"Die DIP-API antwortete mit {(int)antwort.StatusCode} {antwort.ReasonPhrase}."
            });
        }
    }
}

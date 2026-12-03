namespace Pogers.Infrastructure.Http
{
    /// <summary>
    /// Haelt jede Anfrage an, bis der Taktgeber ihrer Quelle sie freigibt
    /// </summary>
    public class DrosselHandler : DelegatingHandler
    {
        private readonly Taktgeber _takt;

        public DrosselHandler(Taktgeber takt) => _takt = takt;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage anfrage, CancellationToken ct)
        {
            await _takt.WarteAufFreigabeAsync(ct);
            return await base.SendAsync(anfrage, ct);
        }
    }
}

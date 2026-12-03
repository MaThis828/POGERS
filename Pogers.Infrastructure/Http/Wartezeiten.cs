using System.Net;

namespace Pogers.Infrastructure.Http
{
    /// <summary>
    /// Wartezeiten fuer Wiederholungen
    /// </summary>
    public static class Wartezeiten
    {
        /// <returns>Wartezeit nach 429, sonst null fuer den normalen Anstieg</returns>
        public static TimeSpan? Bei429(HttpResponseMessage? antwort, TimeSpan mindestens)
        {
            if (antwort?.StatusCode != HttpStatusCode.TooManyRequests)
                return null;

            var vomServer = antwort.Headers.RetryAfter?.Delta
                ?? (antwort.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow);

            return vomServer > mindestens ? vomServer : mindestens;
        }
    }
}

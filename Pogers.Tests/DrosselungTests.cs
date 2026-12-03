using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using Pogers.Infrastructure.Http;

namespace Pogers.Tests
{
    public class DrosselungTests
    {
        [Fact]
        public async Task Zwischen_zwei_Anfragen_liegt_mindestens_der_Abstand()
        {
            var fake = new FakeHttpMessageHandler().RespondWithJson("{}").RespondWithJson("{}");
            using var http = new HttpClient(new DrosselHandler(new Taktgeber(TimeSpan.FromMilliseconds(300))) { InnerHandler = fake });

            await http.GetAsync("https://quelle.test/1");
            var uhr = Stopwatch.StartNew();
            await http.GetAsync("https://quelle.test/2");

            Assert.True(uhr.ElapsedMilliseconds >= 250, $"Nur {uhr.ElapsedMilliseconds} ms Abstand");
        }

        [Fact]
        public async Task Die_erste_Anfrage_wartet_nicht()
        {
            var fake = new FakeHttpMessageHandler().RespondWithJson("{}");
            using var http = new HttpClient(new DrosselHandler(new Taktgeber(TimeSpan.FromSeconds(30))) { InnerHandler = fake });

            var uhr = Stopwatch.StartNew();
            await http.GetAsync("https://quelle.test/1");

            Assert.True(uhr.ElapsedMilliseconds < 1000);
        }

        [Fact]
        public void Bei_429_wird_mindestens_die_feste_Wartezeit_gewartet()
        {
            using var antwort = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

            Assert.Equal(TimeSpan.FromSeconds(120), Wartezeiten.Bei429(antwort, TimeSpan.FromSeconds(120)));
        }

        [Fact]
        public void Ein_laengeres_Retry_After_des_Servers_gilt()
        {
            using var antwort = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            antwort.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(300));

            Assert.Equal(TimeSpan.FromSeconds(300), Wartezeiten.Bei429(antwort, TimeSpan.FromSeconds(120)));
        }

        [Fact]
        public void Andere_Fehler_nutzen_den_normalen_Anstieg()
        {
            using var antwort = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

            Assert.Null(Wartezeiten.Bei429(antwort, TimeSpan.FromSeconds(120)));
            Assert.Null(Wartezeiten.Bei429(null, TimeSpan.FromSeconds(120)));
        }
    }
}

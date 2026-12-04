using Pogers.Core.Zeitplanung;

namespace Pogers.Tests
{
    public class WiederholungTests
    {
        [Fact]
        public async Task Erfolg_beim_ersten_Versuch_braucht_keinen_zweiten()
        {
            var versuche = 0;

            await Wiederholung.MitZweitemVersuchAsync(_ => { versuche++; return Task.CompletedTask; },
                TimeSpan.Zero, _ => true, _ => { });

            Assert.Equal(1, versuche);
        }

        [Fact]
        public async Task Nach_einem_Fehler_folgt_ein_zweiter_Versuch()
        {
            var versuche = 0;
            Exception? gemeldet = null;

            await Wiederholung.MitZweitemVersuchAsync(_ =>
                {
                    if (++versuche == 1)
                        throw new HttpRequestException("500");
                    return Task.CompletedTask;
                },
                TimeSpan.Zero, _ => true, fehler => gemeldet = fehler);

            Assert.Equal(2, versuche);
            Assert.IsType<HttpRequestException>(gemeldet);
        }

        [Fact]
        public async Task Scheitert_auch_der_zweite_Versuch_kommt_sein_Fehler_durch()
        {
            var versuche = 0;

            var fehler = await Assert.ThrowsAsync<HttpRequestException>(() => Wiederholung.MitZweitemVersuchAsync(
                _ => throw new HttpRequestException($"Versuch {++versuche}"), TimeSpan.Zero, _ => true, _ => { }));

            Assert.Equal("Versuch 2", fehler.Message);
        }

        [Fact]
        public async Task Nicht_wiederholbare_Fehler_kommen_sofort_durch()
        {
            var versuche = 0;

            await Assert.ThrowsAsync<InvalidOperationException>(() => Wiederholung.MitZweitemVersuchAsync(
                _ => { versuche++; throw new InvalidOperationException("Bot-Schutz"); },
                TimeSpan.Zero, f => f is not InvalidOperationException, _ => { }));

            Assert.Equal(1, versuche);
        }

        [Fact]
        public async Task Ein_Abbruch_wird_nicht_wiederholt()
        {
            using var abbruch = new CancellationTokenSource();
            var versuche = 0;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Wiederholung.MitZweitemVersuchAsync(
                ct => { versuche++; abbruch.Cancel(); ct.ThrowIfCancellationRequested(); return Task.CompletedTask; },
                TimeSpan.Zero, _ => true, _ => { }, abbruch.Token));

            Assert.Equal(1, versuche);
        }
    }
}

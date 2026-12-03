using Pogers.Core.Zeitplanung;

namespace Pogers.Tests
{
    public class TaeglicherZeitplanTests
    {
        private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        private static readonly TimeOnly DreiUhr = new(3, 0);

        [Fact]
        public void Vor_der_Uhrzeit_laeuft_er_noch_am_selben_Tag()
        {
            var jetzt = new DateTimeOffset(2026, 12, 3, 1, 30, 0, TimeSpan.FromHours(1));

            Assert.Equal(new DateTimeOffset(2026, 12, 3, 3, 0, 0, TimeSpan.FromHours(1)),
                TaeglicherZeitplan.NaechsterLauf(jetzt, DreiUhr, Berlin));
        }

        [Fact]
        public void Nach_der_Uhrzeit_laeuft_er_am_naechsten_Tag()
        {
            var jetzt = new DateTimeOffset(2026, 12, 3, 14, 0, 0, TimeSpan.FromHours(1));

            Assert.Equal(new DateTimeOffset(2026, 12, 4, 3, 0, 0, TimeSpan.FromHours(1)),
                TaeglicherZeitplan.NaechsterLauf(jetzt, DreiUhr, Berlin));
        }

        [Fact]
        public void Genau_zur_Uhrzeit_ist_der_naechste_Lauf_morgen()
        {
            var jetzt = new DateTimeOffset(2026, 12, 3, 3, 0, 0, TimeSpan.FromHours(1));

            Assert.Equal(new DateTimeOffset(2026, 12, 4, 3, 0, 0, TimeSpan.FromHours(1)),
                TaeglicherZeitplan.NaechsterLauf(jetzt, DreiUhr, Berlin));
        }

        [Fact]
        public void Rechnet_in_der_Zeitzone_auch_wenn_jetzt_in_UTC_kommt()
        {
            var jetzt = new DateTimeOffset(2026, 12, 3, 2, 30, 0, TimeSpan.Zero);

            Assert.Equal(new DateTimeOffset(2026, 12, 4, 3, 0, 0, TimeSpan.FromHours(1)),
                TaeglicherZeitplan.NaechsterLauf(jetzt, DreiUhr, Berlin));
        }

        [Fact]
        public void Nach_der_Zeitumstellung_gilt_die_Sommerzeit()
        {
            var jetzt = new DateTimeOffset(2027, 3, 27, 12, 0, 0, TimeSpan.FromHours(1));

            Assert.Equal(new DateTimeOffset(2027, 3, 28, 3, 0, 0, TimeSpan.FromHours(2)),
                TaeglicherZeitplan.NaechsterLauf(jetzt, DreiUhr, Berlin));
        }

        [Fact]
        public void Eine_Uhrzeit_in_der_Sprungstunde_wird_eine_Stunde_spaeter()
        {
            var jetzt = new DateTimeOffset(2027, 3, 27, 12, 0, 0, TimeSpan.FromHours(1));

            Assert.Equal(new DateTimeOffset(2027, 3, 28, 3, 30, 0, TimeSpan.FromHours(2)),
                TaeglicherZeitplan.NaechsterLauf(jetzt, new TimeOnly(2, 30), Berlin));
        }
    }
}

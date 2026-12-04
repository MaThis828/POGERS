namespace Pogers.Core.Zeitplanung
{
    /// <summary>
    /// Berechnet den naechsten Lauf eines taeglichen Jobs zu einer festen Uhrzeit in einer Zeitzone
    /// </summary>
    public static class TaeglicherZeitplan
    {
        /// <summary>
        /// Erster Zeitpunkt nach jetzt, an dem es in der Zeitzone die Uhrzeit ist
        /// </summary>
        public static DateTimeOffset NaechsterLauf(DateTimeOffset jetzt, TimeOnly uhrzeit, TimeZoneInfo zone)
        {
            var heute = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(jetzt, zone).DateTime);

            for (var tage = 0; ; tage++)
            {
                var kandidat = ZeitpunktInZone(heute.AddDays(tage), uhrzeit, zone);
                if (kandidat > jetzt)
                    return kandidat;
            }
        }

        /// <summary>
        /// Faellig, wenn seit dem letzten erfolgreichen Lauf ein Termin verstrichen ist
        /// </summary>
        public static bool ImportFaellig(DateTimeOffset? letzterErfolg, DateTimeOffset jetzt, TimeOnly uhrzeit, TimeZoneInfo zone)
        {
            if (letzterErfolg is null)
                return true;

            var letzterTermin = NaechsterLauf(letzterErfolg.Value, uhrzeit, zone);
            return letzterTermin <= jetzt;
        }

        private static DateTimeOffset ZeitpunktInZone(DateOnly tag, TimeOnly uhrzeit, TimeZoneInfo zone)
        {
            var lokal = tag.ToDateTime(uhrzeit);

            // Bei der Umstellung auf Sommerzeit gibt es 02:00 bis 03:00 nicht
            if (zone.IsInvalidTime(lokal))
                lokal = lokal.AddHours(1);

            return new DateTimeOffset(lokal, zone.GetUtcOffset(lokal));
        }
    }
}

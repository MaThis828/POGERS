namespace Pogers.Infrastructure.Http
{
    /// <summary>
    /// Fair-Use-Regeln fuer alle externen Quellen, doppelt so vorsichtig wie abgeordnetenwatch verlangt
    /// </summary>
    public class DrosselungOptions
    {
        /// <summary>Mindestabstand zwischen zwei Anfragen an dieselbe Quelle</summary>
        public double AbstandSekunden { get; set; } = 2;

        /// <summary>Erste Wartezeit vor einer Wiederholung nach 5xx oder Timeout, danach wachsend</summary>
        public double WiederholungSekunden { get; set; } = 4;

        /// <summary>Wartezeit nach 429, ein laengeres Retry-After des Servers gilt vorrangig</summary>
        public double WartezeitBei429Sekunden { get; set; } = 120;
    }
}

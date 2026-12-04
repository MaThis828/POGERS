namespace Pogers.Core.Zeitplanung
{
    /// <summary>
    /// Zweiter Versuch eines ganzen Schritts nach einer Pause, fuer Quellen mit voruebergehenden Ausfaellen
    /// </summary>
    public static class Wiederholung
    {
        public static async Task MitZweitemVersuchAsync(
            Func<CancellationToken, Task> schritt,
            TimeSpan pause,
            Func<Exception, bool> wiederholbar,
            Action<Exception> vorDerPause,
            CancellationToken ct = default)
        {
            try
            {
                await schritt(ct);
                return;
            }
            catch (Exception fehler) when (!ct.IsCancellationRequested && wiederholbar(fehler))
            {
                vorDerPause(fehler);
            }

            await Task.Delay(pause, ct);
            await schritt(ct);
        }
    }
}

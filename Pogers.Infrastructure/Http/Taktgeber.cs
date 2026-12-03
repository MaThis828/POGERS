namespace Pogers.Infrastructure.Http
{
    /// <summary>
    /// Gibt Anfragen an eine Quelle nur im Mindestabstand frei, auch ueber mehrere Aufrufer hinweg
    /// </summary>
    public sealed class Taktgeber
    {
        private readonly TimeSpan _abstand;
        private readonly SemaphoreSlim _sperre = new(1, 1);
        private DateTimeOffset _naechsteFreigabe = DateTimeOffset.MinValue;

        public Taktgeber(TimeSpan abstand) => _abstand = abstand;

        public async Task WarteAufFreigabeAsync(CancellationToken ct)
        {
            await _sperre.WaitAsync(ct);
            try
            {
                var warten = _naechsteFreigabe - DateTimeOffset.UtcNow;
                if (warten > TimeSpan.Zero)
                    await Task.Delay(warten, ct);

                _naechsteFreigabe = DateTimeOffset.UtcNow + _abstand;
            }
            finally
            {
                _sperre.Release();
            }
        }
    }
}

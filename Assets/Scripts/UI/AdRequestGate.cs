namespace SlimeBreaker
{
    /// <summary>
    /// Allows one outstanding ad request at a time. An ad blocker can swallow a request without ever answering, so a request
    /// expires after <see cref="TimeoutSeconds"/> instead of blocking every later try.
    /// </summary>
    public class AdRequestGate
    {
        public const float TimeoutSeconds = 8f;

        int ticket;
        bool pending;
        float startedAt;

        public bool Busy(float now) => pending && now - startedAt < TimeoutSeconds;

        public int Begin(float now)
        {
            pending = true;
            startedAt = now;
            return ++ticket;
        }

        /// <summary>Stops waiting for the current request (network changed, player asked again).</summary>
        public void Abandon() => pending = false;

        /// <summary>True when the answer belongs to the newest request; answers to older ones say nothing about the network now.</summary>
        public bool End(int answered)
        {
            if (answered != ticket)
                return false;
            pending = false;
            return true;
        }
    }
}

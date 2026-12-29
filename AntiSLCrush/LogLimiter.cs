using System;

namespace AntiSLCrush
{
    // For messages of the game that a client can cause without being disconnected. Can be used from any thread.
    internal sealed class LogLimiter
    {
        private const int MaxPerSecond = 10;

        private readonly object _lock = new();
        private int _windowStart;
        private int _count;

        internal bool Allow()
        {
            int now = Environment.TickCount;

            lock (_lock)
            {
                if (unchecked((uint)(now - _windowStart)) >= 1000)
                {
                    _windowStart = now;
                    _count = 0;
                }

                return ++_count <= MaxPerSecond;
            }
        }
    }
}

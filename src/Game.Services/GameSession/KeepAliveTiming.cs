using System;

namespace Game.Services
{
    public sealed class KeepAliveTiming
    {
        public KeepAliveTiming(TimeSpan period, int missesToDrop)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(period, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(missesToDrop);

            Period = period;
            MissesToDrop = missesToDrop;
        }

        public TimeSpan Period { get; }

        public int MissesToDrop { get; }
    }
}

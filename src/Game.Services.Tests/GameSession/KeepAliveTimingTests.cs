using System;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class KeepAliveTimingTests
    {
        private const int ThreeMisses = 3;

        private static readonly TimeSpan _fiveSeconds = TimeSpan.FromSeconds(5);

        [Fact]
        public void Test_Constructor_WithAPeriodAndMisses_KeepsThePeriod()
        {
            var keepAliveTiming = new KeepAliveTiming(_fiveSeconds, ThreeMisses);

            Assert.Equal(_fiveSeconds, keepAliveTiming.Period);
        }

        [Fact]
        public void Test_Constructor_WithAPeriodAndMisses_KeepsTheMisses()
        {
            var keepAliveTiming = new KeepAliveTiming(_fiveSeconds, ThreeMisses);

            Assert.Equal(ThreeMisses, keepAliveTiming.MissesToDrop);
        }
    }
}

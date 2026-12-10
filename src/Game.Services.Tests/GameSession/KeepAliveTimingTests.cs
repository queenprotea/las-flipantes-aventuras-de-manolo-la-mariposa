using System;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class KeepAliveTimingTests
    {
        private const int ThreeMisses = 3;
        private const int NoMisses = 0;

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

        [Fact]
        public void Test_Constructor_WithoutPeriod_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeepAliveTiming(TimeSpan.Zero, ThreeMisses));
        }

        [Fact]
        public void Test_Constructor_WithoutMisses_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeepAliveTiming(_fiveSeconds, NoMisses));
        }
    }
}

using System;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class MaintenanceTimingTests
    {
        private static readonly TimeSpan _oneMinute = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan _negativePeriod = TimeSpan.FromSeconds(-1);

        [Fact]
        public void Test_Constructor_WithAPeriod_KeepsThePeriod()
        {
            var maintenanceTiming = new MaintenanceTiming(_oneMinute);

            Assert.Equal(_oneMinute, maintenanceTiming.Period);
        }

        [Fact]
        public void Test_Constructor_WithANegativePeriod_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MaintenanceTiming(_negativePeriod));
        }

        [Fact]
        public void Test_Constructor_WithoutPeriod_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MaintenanceTiming(TimeSpan.Zero));
        }
    }
}

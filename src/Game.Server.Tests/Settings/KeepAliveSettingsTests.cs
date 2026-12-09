using System;
using System.Collections.Generic;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class KeepAliveSettingsTests
    {
        private const string PeriodKey = "KeepAlive:PeriodSeconds";
        private const string MissesKey = "KeepAlive:MissesToDrop";
        private const string PeriodText = "5";
        private const string MissesText = "3";
        private const string ZeroText = "0";
        private const int ThreeMisses = 3;

        private static readonly TimeSpan _fiveSeconds = TimeSpan.FromSeconds(5);

        [Fact]
        public void Test_Read_WithPositiveValues_ReadsThePeriodInSeconds()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateKeepAliveValues(PeriodText, MissesText));

            KeepAliveSettings settings = KeepAliveSettings.Read(configuration);

            Assert.Equal(_fiveSeconds, settings.Period);
        }

        [Fact]
        public void Test_Read_WithPositiveValues_ReadsTheMisses()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateKeepAliveValues(PeriodText, MissesText));

            KeepAliveSettings settings = KeepAliveSettings.Read(configuration);

            Assert.Equal(ThreeMisses, settings.MissesToDrop);
        }

        [Theory]
        [InlineData(ZeroText, MissesText)]
        [InlineData(PeriodText, ZeroText)]
        public void Test_Read_WithAZeroValue_ThrowsInvalidOperationException(string periodText, string missesText)
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateKeepAliveValues(periodText, missesText));

            Assert.Throws<InvalidOperationException>(() => KeepAliveSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => KeepAliveSettings.Read(configuration));
        }

        private static Dictionary<string, string?> CreateKeepAliveValues(string periodText, string missesText)
        {
            var keepAliveValues = new Dictionary<string, string?>
            {
                { PeriodKey, periodText },
                { MissesKey, missesText },
            };

            return keepAliveValues;
        }
    }
}

using System;
using System.Collections.Generic;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class HistorySettingsTests
    {
        private const string MatchesPerPageKey = "History:MatchesPerPage";
        private const string MatchesPerPageText = "10";
        private const string ZeroText = "0";
        private const int MatchesPerPage = 10;

        [Fact]
        public void Test_Read_WithPageSize_ReturnsThePageSize()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { MatchesPerPageKey, MatchesPerPageText } });

            HistorySettings settings = HistorySettings.Read(configuration);

            Assert.Equal(MatchesPerPage, settings.MatchesPerPage);
        }

        [Fact]
        public void Test_Read_WithZeroPageSize_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { MatchesPerPageKey, ZeroText } });

            Assert.Throws<InvalidOperationException>(() => HistorySettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => HistorySettings.Read(configuration));
        }
    }
}

using System;
using System.Collections.Generic;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class DatabaseCommandSettingsTests
    {
        private const string CommandTimeoutKey = "Database:CommandTimeoutSeconds";
        private const string CommandTimeoutText = "10";
        private const string ZeroText = "0";
        private const int CommandTimeoutSeconds = 10;

        [Fact]
        public void Test_Read_WithCommandTimeout_ReturnsTheCommandTimeout()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { CommandTimeoutKey, CommandTimeoutText } });

            DatabaseCommandSettings settings = DatabaseCommandSettings.Read(configuration);

            Assert.Equal(CommandTimeoutSeconds, settings.CommandTimeoutSeconds);
        }

        [Fact]
        public void Test_Read_WithZeroCommandTimeout_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { CommandTimeoutKey, ZeroText } });

            Assert.Throws<InvalidOperationException>(() => DatabaseCommandSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => DatabaseCommandSettings.Read(configuration));
        }
    }
}

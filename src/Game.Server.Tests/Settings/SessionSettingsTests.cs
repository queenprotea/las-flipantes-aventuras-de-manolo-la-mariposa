using System;
using System.Collections.Generic;

using Game.Services;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class SessionSettingsTests
    {
        private const string MaintenancePeriodKey = "Session:MaintenancePeriodSeconds";
        private const string ReceiveTimeoutKey = "Session:ReceiveTimeoutMinutes";
        private const string SendTimeoutKey = "Session:SendTimeoutSeconds";
        private const string MaintenancePeriodText = "30";
        private const string ReceiveTimeoutText = "10";
        private const string SendTimeoutText = "5";
        private const string ZeroText = "0";
        private const string InvalidBase64Key = "esto-no-es-base64!";
        private const int ShortKeyBytes = 16;

        private static readonly TimeSpan _maintenancePeriod = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _receiveTimeout = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan _sendTimeout = TimeSpan.FromSeconds(5);
        private static readonly byte[] _signingKey = new byte[SessionTokenIssuer.ShortestSigningKeyBytes];
        private static readonly string _encodedSigningKey = Convert.ToBase64String(_signingKey);
        private static readonly string _encodedShortKey = Convert.ToBase64String(new byte[ShortKeyBytes]);

        [Fact]
        public void Test_Read_WithPositiveTimes_ReturnsTheMaintenancePeriod()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateSessionValues(MaintenancePeriodText));

            SessionSettings settings = SessionSettings.Read(configuration);

            Assert.Equal(_maintenancePeriod, settings.MaintenancePeriod);
        }

        [Fact]
        public void Test_Read_WithPositiveTimes_ReturnsTheReceiveTimeout()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateSessionValues(MaintenancePeriodText));

            SessionSettings settings = SessionSettings.Read(configuration);

            Assert.Equal(_receiveTimeout, settings.ReceiveTimeout);
        }

        [Fact]
        public void Test_Read_WithPositiveTimes_ReturnsTheSendTimeout()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateSessionValues(MaintenancePeriodText));

            SessionSettings settings = SessionSettings.Read(configuration);

            Assert.Equal(_sendTimeout, settings.SendTimeout);
        }

        [Fact]
        public void Test_Read_WithZeroMaintenancePeriod_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateSessionValues(ZeroText));

            Assert.Throws<InvalidOperationException>(() => SessionSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => SessionSettings.Read(configuration));
        }

        [Fact]
        public void Test_DecodeSigningKey_WithValidKey_ReturnsTheKeyBytes()
        {
            byte[] decodedKey = SessionSettings.DecodeSigningKey(_encodedSigningKey);

            Assert.Equal(_signingKey, decodedKey);
        }

        [Fact]
        public void Test_DecodeSigningKey_WithShortKey_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => SessionSettings.DecodeSigningKey(_encodedShortKey));
        }

        [Fact]
        public void Test_DecodeSigningKey_WithInvalidBase64_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => SessionSettings.DecodeSigningKey(InvalidBase64Key));
        }

        [Fact]
        public void Test_DecodeSigningKey_WithoutKey_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => SessionSettings.DecodeSigningKey(null));
        }

        private static Dictionary<string, string?> CreateSessionValues(string maintenancePeriodText)
        {
            var sessionValues = new Dictionary<string, string?>
            {
                { MaintenancePeriodKey, maintenancePeriodText },
                { ReceiveTimeoutKey, ReceiveTimeoutText },
                { SendTimeoutKey, SendTimeoutText },
            };

            return sessionValues;
        }
    }
}

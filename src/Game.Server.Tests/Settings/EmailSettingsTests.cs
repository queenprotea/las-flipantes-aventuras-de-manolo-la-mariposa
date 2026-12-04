using System;
using System.Collections.Generic;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class EmailSettingsTests
    {
        private const string UsesRealServerKey = "Email:UsesRealServer";
        private const string SenderAddressKey = "Email:SenderAddress";
        private const string SenderNameKey = "Email:SenderName";
        private const string SendTimeoutKey = "Email:SendTimeoutSeconds";
        private const string LocalHostKey = "Email:Local:Host";
        private const string LocalPortKey = "Email:Local:Port";
        private const string RealHostKey = "Email:Real:Host";
        private const string RealPortKey = "Email:Real:Port";
        private const string TrueText = "true";
        private const string FalseText = "false";
        private const string BlankText = "   ";
        private const string ZeroText = "0";
        private const string SenderAddress = "torres@torres.mx";
        private const string SenderName = "Torres";
        private const string SendTimeoutText = "10";
        private const string LocalHost = "localhost";
        private const string LocalPortText = "1025";
        private const string RealHost = "smtp.torres.mx";
        private const string RealPortText = "587";
        private const string SmtpUserName = "torres";
        private const string SmtpPassword = "clave-de-prueba";
        private const int SendTimeoutSeconds = 10;
        private const int LocalPort = 1025;
        private const int RealPort = 587;

        [Fact]
        public void Test_Read_UsingTheLocalServer_ChoosesTheLocalHost()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(FalseText));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(LocalHost, settings.ChosenHost);
        }

        [Fact]
        public void Test_Read_UsingTheLocalServer_ChoosesTheLocalPort()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(FalseText));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(LocalPort, settings.ChosenPort);
        }

        [Fact]
        public void Test_Read_UsingTheRealServer_ChoosesTheRealHost()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(TrueText));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(RealHost, settings.ChosenHost);
        }

        [Fact]
        public void Test_Read_UsingTheRealServer_ChoosesTheRealPort()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(TrueText));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(RealPort, settings.ChosenPort);
        }

        [Fact]
        public void Test_Read_UsingTheLocalServerWithoutRealPort_ChoosesTheLocalPort()
        {
            Dictionary<string, string?> emailValues = CreateEmailValues(FalseText);
            emailValues[RealPortKey] = ZeroText;
            IConfiguration configuration = SampleSettings.CreateConfiguration(emailValues);

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(LocalPort, settings.ChosenPort);
        }

        [Theory]
        [InlineData(FalseText, SenderAddressKey, BlankText)]
        [InlineData(FalseText, SenderNameKey, BlankText)]
        [InlineData(FalseText, SendTimeoutKey, ZeroText)]
        [InlineData(FalseText, LocalHostKey, BlankText)]
        [InlineData(TrueText, RealPortKey, ZeroText)]
        public void Test_Read_WithAMissingValue_ThrowsInvalidOperationException(string usesRealServerText, string missingKey, string missingValue)
        {
            Dictionary<string, string?> emailValues = CreateEmailValues(usesRealServerText);
            emailValues[missingKey] = missingValue;
            IConfiguration configuration = SampleSettings.CreateConfiguration(emailValues);

            Assert.Throws<InvalidOperationException>(() => EmailSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => EmailSettings.Read(configuration));
        }

        [Fact]
        public void Test_CreateSender_ForTheLocalServerWithoutCredentials_AcceptsIt()
        {
            EmailSettings settings = CreateSettings(false);

            Exception? rejection = Record.Exception(() => settings.CreateSender(null, null));

            Assert.Null(rejection);
        }

        [Fact]
        public void Test_CreateSender_ForTheRealServerWithCredentials_AcceptsIt()
        {
            EmailSettings settings = CreateSettings(true);

            Exception? rejection = Record.Exception(() => settings.CreateSender(SmtpUserName, SmtpPassword));

            Assert.Null(rejection);
        }

        [Theory]
        [InlineData(SmtpUserName, null)]
        [InlineData(null, SmtpPassword)]
        [InlineData(BlankText, SmtpPassword)]
        public void Test_CreateSender_ForTheRealServerWithIncompleteCredentials_ThrowsInvalidOperationException(string? smtpUserName, string? smtpPassword)
        {
            EmailSettings settings = CreateSettings(true);

            Assert.Throws<InvalidOperationException>(() => settings.CreateSender(smtpUserName, smtpPassword));
        }

        private static EmailSettings CreateSettings(bool usesRealServer)
        {
            var settings = new EmailSettings
            {
                UsesRealServer = usesRealServer,
                SenderAddress = SenderAddress,
                SenderName = SenderName,
                SendTimeoutSeconds = SendTimeoutSeconds,
                Local = new EmailServerSetting { Host = LocalHost, Port = LocalPort },
                Real = new EmailServerSetting { Host = RealHost, Port = RealPort, UsesStartTls = true },
            };

            return settings;
        }

        private static Dictionary<string, string?> CreateEmailValues(string usesRealServerText)
        {
            var emailValues = new Dictionary<string, string?>
            {
                { UsesRealServerKey, usesRealServerText },
                { SenderAddressKey, SenderAddress },
                { SenderNameKey, SenderName },
                { SendTimeoutKey, SendTimeoutText },
                { LocalHostKey, LocalHost },
                { LocalPortKey, LocalPortText },
                { RealHostKey, RealHost },
                { RealPortKey, RealPortText },
            };

            return emailValues;
        }
    }
}

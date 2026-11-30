using System;
using System.Collections.Generic;

using Game.Services;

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
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(FalseText, SenderAddress));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(LocalHost, settings.ChosenHost);
        }

        [Fact]
        public void Test_Read_UsingTheLocalServer_ChoosesTheLocalPort()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(FalseText, SenderAddress));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(LocalPort, settings.ChosenPort);
        }

        [Fact]
        public void Test_Read_UsingTheRealServer_ChoosesTheRealHost()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(TrueText, SenderAddress));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(RealHost, settings.ChosenHost);
        }

        [Fact]
        public void Test_Read_UsingTheRealServer_ChoosesTheRealPort()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(TrueText, SenderAddress));

            EmailSettings settings = EmailSettings.Read(configuration);

            Assert.Equal(RealPort, settings.ChosenPort);
        }

        [Fact]
        public void Test_Read_WithoutSenderAddress_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateEmailValues(FalseText, string.Empty));

            Assert.Throws<InvalidOperationException>(() => EmailSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => EmailSettings.Read(configuration));
        }

        [Fact]
        public void Test_CreateSender_ForTheLocalServer_ReturnsASender()
        {
            EmailSettings settings = CreateSettings(false);

            EmailSender emailSender = settings.CreateSender(null, null);

            Assert.NotNull(emailSender);
        }

        [Fact]
        public void Test_CreateSender_ForTheRealServerWithCredentials_ReturnsASender()
        {
            EmailSettings settings = CreateSettings(true);

            EmailSender emailSender = settings.CreateSender(SmtpUserName, SmtpPassword);

            Assert.NotNull(emailSender);
        }

        [Fact]
        public void Test_CreateSender_ForTheRealServerWithoutPassword_ThrowsInvalidOperationException()
        {
            EmailSettings settings = CreateSettings(true);

            Assert.Throws<InvalidOperationException>(() => settings.CreateSender(SmtpUserName, null));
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

        private static Dictionary<string, string?> CreateEmailValues(string usesRealServerText, string senderAddress)
        {
            var emailValues = new Dictionary<string, string?>
            {
                { UsesRealServerKey, usesRealServerText },
                { SenderAddressKey, senderAddress },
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

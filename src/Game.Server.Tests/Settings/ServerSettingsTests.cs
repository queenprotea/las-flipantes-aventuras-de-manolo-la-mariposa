using System;
using System.Collections.Generic;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class ServerSettingsTests
    {
        private const string NetTcpPortKey = "Server:NetTcpPort";
        private const string PublishesMetadataKey = "Server:PublishesServiceMetadata";
        private const string MetadataPortKey = "Server:MetadataHttpPort";
        private const string NetTcpPortText = "8090";
        private const string MetadataPortText = "8091";
        private const string ZeroText = "0";
        private const string TrueText = "true";
        private const int NetTcpPort = 8090;
        private const int MetadataPort = 8091;

        [Fact]
        public void Test_Read_WithPort_ReturnsThePort()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { NetTcpPortKey, NetTcpPortText } });

            ServerSettings settings = ServerSettings.Read(configuration);

            Assert.Equal(NetTcpPort, settings.NetTcpPort);
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => ServerSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithZeroPort_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { NetTcpPortKey, ZeroText } });

            Assert.Throws<InvalidOperationException>(() => ServerSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_PublishingMetadataWithoutPort_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { NetTcpPortKey, NetTcpPortText }, { PublishesMetadataKey, TrueText } });

            Assert.Throws<InvalidOperationException>(() => ServerSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_PublishingMetadataWithPort_ReturnsTheMetadataPort()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { NetTcpPortKey, NetTcpPortText }, { PublishesMetadataKey, TrueText }, { MetadataPortKey, MetadataPortText } });

            ServerSettings settings = ServerSettings.Read(configuration);

            Assert.Equal(MetadataPort, settings.MetadataHttpPort);
        }
    }
}

using System.ServiceModel;

using Torres.Client.Connection;

using Xunit;

namespace Torres.Client.Tests
{
    public sealed class NetTcpBindingFactoryTests
    {
        [Fact]
        public void Test_CreateBinding_ForAnyService_EncryptsTheTransport()
        {
            NetTcpBinding binding = NetTcpBindingFactory.CreateBinding();

            Assert.Equal(SecurityMode.Transport, binding.Security.Mode);
        }

        [Fact]
        public void Test_CreateBinding_ForAnyService_SendsNoClientCertificate()
        {
            NetTcpBinding binding = NetTcpBindingFactory.CreateBinding();

            Assert.Equal(TcpClientCredentialType.None, binding.Security.Transport.ClientCredentialType);
        }
    }
}

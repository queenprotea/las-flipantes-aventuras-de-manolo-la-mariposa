using System.ServiceModel;

namespace Torres.Client.Connection
{
    internal static class NetTcpBindingFactory
    {
        internal static NetTcpBinding CreateBinding()
        {
            var binding = new NetTcpBinding(SecurityMode.Transport);
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.None;

            return binding;
        }
    }
}

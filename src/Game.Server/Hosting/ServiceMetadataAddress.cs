using System;

using CoreWCF.Configuration;

namespace Game.Server
{
    internal sealed class ServiceMetadataAddress
    {
        private readonly Uri _metadataAddress;

        internal ServiceMetadataAddress(Uri metadataBaseAddress, string servicePath)
        {
            _metadataAddress = new Uri(metadataBaseAddress, servicePath);
        }

        internal void AddTo(ServiceOptions serviceOptions)
        {
            ArgumentNullException.ThrowIfNull(serviceOptions);

            serviceOptions.BaseAddresses.Add(_metadataAddress);
        }
    }
}

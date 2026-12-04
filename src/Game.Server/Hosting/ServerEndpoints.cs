using System;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;

using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;
using CoreWCF.Description;

using Game.Contracts;
using Game.Services;

using log4net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Game.Server
{
    public sealed class ServerEndpoints
    {
        private const string MetadataHostName = "localhost";
        private const string MetadataPublishedMessage = "Service metadata published on {0}";

        private static readonly ILog _log = LogManager.GetLogger(typeof(ServerEndpoints));

        private readonly ServerSettings _serverSettings;
        private readonly SessionSettings _sessionSettings;
        private readonly X509Certificate2 _serverCertificate;
        private readonly Uri _metadataBaseAddress;

        public ServerEndpoints(ServerSettings serverSettings, SessionSettings sessionSettings, X509Certificate2 serverCertificate)
        {
            _serverSettings = serverSettings;
            _sessionSettings = sessionSettings;
            _serverCertificate = serverCertificate;
            _metadataBaseAddress = new UriBuilder(Uri.UriSchemeHttp, MetadataHostName, serverSettings.MetadataHttpPort).Uri;
        }

        public void ConfigureHost(WebApplicationBuilder builder)
        {
            builder.WebHost.UseNetTcp(_serverSettings.NetTcpPort);
            builder.Services.AddServiceModelServices();
            if (_serverSettings.PublishesServiceMetadata)
            {
                builder.WebHost.ConfigureKestrel(kestrelOptions => kestrelOptions.ListenLocalhost(_serverSettings.MetadataHttpPort));
                builder.Services.AddServiceModelMetadata();
            }
        }

        public void Publish(WebApplication app)
        {
            if (_serverSettings.PublishesServiceMetadata)
            {
                ServiceMetadataBehavior metadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
                metadataBehavior.HttpGetEnabled = true;
                _log.InfoFormat(CultureInfo.InvariantCulture, MetadataPublishedMessage, _metadataBaseAddress);
            }

            app.UseServiceModel(AddEndpoints);
        }

        private static NetTcpBinding CreateBinding()
        {
            var binding = new NetTcpBinding(SecurityMode.Transport);
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.None;

            return binding;
        }

        private NetTcpBinding CreateGameSessionBinding()
        {
            NetTcpBinding gameSessionBinding = CreateBinding();
            gameSessionBinding.ReaderQuotas.MaxArrayLength = ProfileLimits.LargestArrayBytes;
            gameSessionBinding.ReceiveTimeout = _sessionSettings.ReceiveTimeout;
            gameSessionBinding.SendTimeout = _sessionSettings.SendTimeout;

            return gameSessionBinding;
        }

        private void AddEndpoints(IServiceBuilder serviceBuilder)
        {
            AddEndpoint<ServerStatusService, IServerStatusService>(serviceBuilder, CreateBinding(), ServiceEndpointPaths.ServerStatus);
            AddEndpoint<AccountService, IAccountService>(serviceBuilder, CreateBinding(), ServiceEndpointPaths.Account);
            AddEndpoint<RankingService, IRankingService>(serviceBuilder, CreateBinding(), ServiceEndpointPaths.Ranking);
            AddEndpoint<GameSessionService, IGameSessionService>(serviceBuilder, CreateGameSessionBinding(), ServiceEndpointPaths.GameSession);
        }

        private void AddEndpoint<TService, TContract>(IServiceBuilder serviceBuilder, Binding binding, string servicePath)
            where TService : class
        {
            serviceBuilder.AddService<TService>(serviceOptions => AddMetadataAddress(serviceOptions, servicePath));
            serviceBuilder.AddServiceEndpoint<TService, TContract>(binding, servicePath);
            serviceBuilder.ConfigureServiceHostBase<TService>(UseServerCertificate);
        }

        private void UseServerCertificate(ServiceHostBase serviceHost)
        {
            serviceHost.Credentials.ServiceCertificate.Certificate = _serverCertificate;
        }

        private void AddMetadataAddress(ServiceOptions serviceOptions, string servicePath)
        {
            if (_serverSettings.PublishesServiceMetadata)
            {
                var metadataAddress = new Uri(_metadataBaseAddress, servicePath);
                serviceOptions.BaseAddresses.Add(metadataAddress);
            }
        }
    }
}

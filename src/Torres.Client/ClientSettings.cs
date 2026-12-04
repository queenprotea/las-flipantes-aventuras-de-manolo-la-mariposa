using System;
using System.IdentityModel.Selectors;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.ServiceModel.Security;
using System.Text.Json;
using System.Threading.Tasks;

namespace Torres.Client
{
    internal sealed class ClientSettings : IDisposable
    {
        internal const string LocalFolderName = "Torres";

        private const string SettingsFileName = "appsettings.json";
        private const string LocalSettingsFileName = "appsettings.Local.json";
        private const string ServerCertificateName = "torres-server";

        private X509Certificate2? _trustedServerCertificate;

        public string ServerAddress { get; set; } = string.Empty;

        public string ServerCertificatePath { get; set; } = string.Empty;

        public ServicePathSettings ServicePaths { get; set; } = new ServicePathSettings();

        public bool LaunchesDoomAfterPlacement { get; set; }

        public string DoomProgramPath { get; set; } = string.Empty;

        public string DoomWadPath { get; set; } = string.Empty;

        public double FriendshipListRefreshSeconds { get; set; }

        public double InvitationStateRefreshSeconds { get; set; }

        public double SessionCloseTimeoutSeconds { get; set; }

        public double ReconnectionRetrySeconds { get; set; }

        public double ReceiveTimeoutMinutes { get; set; }

        public double SendTimeoutSeconds { get; set; }

        public double StepSilenceMarginSeconds { get; set; }

        internal TimeSpan FriendshipListRefreshPeriod => TimeSpan.FromSeconds(FriendshipListRefreshSeconds);

        internal TimeSpan InvitationStateRefreshPeriod => TimeSpan.FromSeconds(InvitationStateRefreshSeconds);

        internal TimeSpan SessionCloseTimeout => TimeSpan.FromSeconds(SessionCloseTimeoutSeconds);

        internal TimeSpan ReconnectionRetryInterval => TimeSpan.FromSeconds(ReconnectionRetrySeconds);

        internal TimeSpan ReceiveTimeout => TimeSpan.FromMinutes(ReceiveTimeoutMinutes);

        internal TimeSpan SendTimeout => TimeSpan.FromSeconds(SendTimeoutSeconds);

        internal TimeSpan StepSilenceMargin => TimeSpan.FromSeconds(StepSilenceMarginSeconds);

        internal static Task<ClientSettings?> ReadAsync()
        {
            Task<ClientSettings?> settingsReading = Task.Run(Read);

            return settingsReading;
        }

        private static ClientSettings? Read()
        {
            string settingsPath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
            ClientSettings? settings = File.Exists(settingsPath) ? ReadSettingsFile(settingsPath) : null;
            if (settings is null)
            {
                return null;
            }

            string localSettingsPath = Path.Combine(AppContext.BaseDirectory, LocalSettingsFileName);
            ClientSettings? localSettings = File.Exists(localSettingsPath) ? ReadSettingsFile(localSettingsPath) : null;
            settings.TakeLocalValues(localSettings);
            bool isUsable = settings.LoadServerCertificateIfValid();
            ClientSettings? usableSettings = isUsable ? settings : null;

            return usableSettings;
        }

        private bool LoadServerCertificateIfValid()
        {
            string serverCertificatePath = Path.Combine(AppContext.BaseDirectory, ServerCertificatePath);
            bool isValid = Uri.IsWellFormedUriString(ServerAddress, UriKind.Absolute) && ServicePaths.IsComplete() && HasPositiveTimes();
            bool canTrustServer = !string.IsNullOrWhiteSpace(ServerCertificatePath) && File.Exists(serverCertificatePath);
            bool isUsable = isValid && canTrustServer;
            if (isUsable)
            {
                _trustedServerCertificate = X509CertificateLoader.LoadCertificateFromFile(serverCertificatePath);
            }

            return isUsable;
        }

        private void TakeLocalValues(ClientSettings? localSettings)
        {
            if (!string.IsNullOrWhiteSpace(localSettings?.ServerAddress))
            {
                ServerAddress = localSettings.ServerAddress;
            }

            if (!string.IsNullOrWhiteSpace(localSettings?.ServerCertificatePath))
            {
                ServerCertificatePath = localSettings.ServerCertificatePath;
            }
        }

        public void Dispose()
        {
            _trustedServerCertificate?.Dispose();
        }

        private bool HasPositiveTimes()
        {
            bool hasPositiveTimes = (FriendshipListRefreshSeconds > 0) && (InvitationStateRefreshSeconds > 0) && (SessionCloseTimeoutSeconds > 0);
            bool hasPositiveConnectionTimes = HasPositiveConnectionTimes();
            bool hasAllPositiveTimes = hasPositiveTimes && hasPositiveConnectionTimes;

            return hasAllPositiveTimes;
        }

        private bool HasPositiveConnectionTimes()
        {
            bool hasPositiveTimeouts = (ReceiveTimeoutMinutes > 0) && (SendTimeoutSeconds > 0);
            bool hasPositiveConnectionTimes = hasPositiveTimeouts && (ReconnectionRetrySeconds > 0) && (StepSilenceMarginSeconds > 0);

            return hasPositiveConnectionTimes;
        }

        private static ClientSettings? ReadSettingsFile(string settingsPath)
        {
            string settingsJson = File.ReadAllText(settingsPath);
            ClientSettings? settings = JsonSerializer.Deserialize<ClientSettings>(settingsJson);

            return settings;
        }

        internal EndpointAddress CreateEndpointAddress(string servicePath)
        {
            var serviceUri = new Uri(new Uri(ServerAddress), servicePath);
            var endpointAddress = new EndpointAddress(serviceUri, new DnsEndpointIdentity(ServerCertificateName));

            return endpointAddress;
        }

        internal void TrustServerCertificate(ChannelFactory channelFactory)
        {
            if (_trustedServerCertificate is null)
            {
                return;
            }

            var chainPolicy = new X509ChainPolicy
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust,
                RevocationMode = X509RevocationMode.NoCheck,
            };
            chainPolicy.CustomTrustStore.Add(_trustedServerCertificate);
            ClientCredentials clientCredentials = channelFactory.Credentials;
            clientCredentials.ServiceCertificate.SslCertificateAuthentication = new X509ServiceCertificateAuthentication
            {
                CertificateValidationMode = X509CertificateValidationMode.Custom,
                CustomCertificateValidator = X509CertificateValidator.CreateChainTrustValidator(false, chainPolicy),
            };
        }
    }
}

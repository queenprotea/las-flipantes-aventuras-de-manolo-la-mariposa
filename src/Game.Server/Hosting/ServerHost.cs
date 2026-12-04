using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;

using log4net;

using Microsoft.AspNetCore.Builder;

namespace Game.Server
{
    public sealed class ServerHost
    {
        private const string ConfigurationFailedMessage = "The configuration in appsettings.json or in the environment is not valid; the server does not start.";
        private const string CertificateFailedMessage = "The server certificate named by TORRES_SERVER_CERTIFICATE_PATH could not be read with TORRES_SERVER_CERTIFICATE_PASSWORD; the server does not start.";
        private const string ServerCertificateMessage = "Clients must trust the server certificate {0} with SHA-256 fingerprint {1}";
        private const string EmailServerMessage = "Emails are delivered to {0}:{1}";
        private const string ServerListeningMessage = "Server listening on net.tcp port {0}";

        private static readonly ILog _log = LogManager.GetLogger(typeof(ServerHost));

        private readonly string[] _commandLineArguments;

        public ServerHost(string[] commandLineArguments)
        {
            _commandLineArguments = commandLineArguments;
        }

        public async Task RunAsync()
        {
            var hostOptions = new WebApplicationOptions
            {
                Args = _commandLineArguments,
                ContentRootPath = AppContext.BaseDirectory,
            };
            WebApplicationBuilder builder = WebApplication.CreateBuilder(hostOptions);
            HostSettings? hostSettings = ReadSettings(builder);
            if (hostSettings is null)
            {
                return;
            }

            using HostSettings readSettings = hostSettings;
            await RunWithSettingsAsync(builder, readSettings);
        }

        private static HostSettings? ReadSettings(WebApplicationBuilder builder)
        {
            HostSettings? hostSettings = null;
            try
            {
                hostSettings = HostSettings.Read(builder.Configuration);
            }
            catch (InvalidOperationException exception)
            {
                _log.Fatal(ConfigurationFailedMessage, exception);
            }
            catch (CryptographicException exception)
            {
                _log.Fatal(CertificateFailedMessage, exception);
            }
            catch (IOException exception)
            {
                _log.Fatal(CertificateFailedMessage, exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                _log.Fatal(CertificateFailedMessage, exception);
            }

            return hostSettings;
        }

        private static async Task RunWithSettingsAsync(WebApplicationBuilder builder, HostSettings hostSettings)
        {
            var serverEndpoints = new ServerEndpoints(hostSettings.Server, hostSettings.Session, hostSettings.ServerCertificate);
            serverEndpoints.ConfigureHost(builder);
            ServiceRegistration.AddSettingValues(builder.Services, hostSettings);
            ServiceRegistration.AddRepositories(builder.Services, hostSettings.Database);
            ServiceRegistration.AddGameServices(builder.Services);
            WebApplication app = builder.Build();

            var serverStartup = new ServerStartup(app.Services);
            bool isPrepared = await serverStartup.PrepareAsync();
            if (isPrepared)
            {
                serverEndpoints.Publish(app);
                serverStartup.StartSupervisor();
                _log.InfoFormat(CultureInfo.InvariantCulture, EmailServerMessage, hostSettings.Email.ChosenHost, hostSettings.Email.ChosenPort);
                _log.InfoFormat(CultureInfo.InvariantCulture, ServerListeningMessage, hostSettings.Server.NetTcpPort);
                _log.InfoFormat(CultureInfo.InvariantCulture, ServerCertificateMessage, hostSettings.ServerCertificate.Subject, hostSettings.ServerCertificate.GetCertHashString(HashAlgorithmName.SHA256));
                await app.RunAsync();
            }

            await serverStartup.StopAsync();
        }
    }
}

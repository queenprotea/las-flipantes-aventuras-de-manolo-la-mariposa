using System;
using System.Globalization;
using System.Threading.Tasks;

using log4net;

using Microsoft.AspNetCore.Builder;

namespace Game.Server
{
    public sealed class ServerHost
    {
        private const string ConfigurationFailedMessage = "The configuration in appsettings.json or in the environment is not valid; the server does not start.";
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
            if (hostSettings is not null)
            {
                await RunWithSettingsAsync(builder, hostSettings);
            }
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

            return hostSettings;
        }

        private static async Task RunWithSettingsAsync(WebApplicationBuilder builder, HostSettings hostSettings)
        {
            var serverEndpoints = new ServerEndpoints(hostSettings.Server, hostSettings.Session);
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
                await app.RunAsync();
            }

            await serverStartup.StopAsync();
        }
    }
}

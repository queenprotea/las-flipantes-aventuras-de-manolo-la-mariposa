using System;
using System.IO;
using System.Threading.Tasks;

using DotNetEnv;

using Game.Services;

using log4net;
using log4net.Config;

namespace Game.Server
{
    internal static class Program
    {
        private const string LogConfigurationFile = "log4net.config";
        private const string UnhandledFailureMessage = "An unexpected failure stopped the server.";

        private static readonly ILog _log = LogManager.GetLogger(typeof(Program));

        public static async Task Main(string[] args)
        {
            Env.TraversePath().Load();
            ConfigureLogging();
            AppDomain.CurrentDomain.UnhandledException += CurrentDomainOnUnhandledException;
            try
            {
                var serverHost = new ServerHost(args);
                await serverHost.RunAsync();
            }
            catch (Exception exception)
            {
                _log.Fatal(UnhandledFailureMessage, exception);
            }
        }

        private static void ConfigureLogging()
        {
            var configurationFile = new FileInfo(Path.Combine(AppContext.BaseDirectory, LogConfigurationFile));
            XmlConfigurator.Configure(LogManager.GetRepository(typeof(ServerStatusService).Assembly), configurationFile);
        }

        private static void CurrentDomainOnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception unhandledException)
            {
                _log.Fatal(UnhandledFailureMessage, unhandledException);
            }
        }
    }
}

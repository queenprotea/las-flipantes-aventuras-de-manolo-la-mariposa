using System;
using System.Collections.Generic;
using System.IO;

using Game.Contracts;
using Game.Persistence;
using Game.Services;

using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class ServiceRegistrationTests : IDisposable
    {
        private const string UnusedConnectionString = "Host=localhost;Port=5432;Database=torres_sin_uso;Username=torres_app";
        private const int CommandTimeoutSeconds = 10;
        private const string AvatarFolderName = "torres-avatares-de-registro";
        private const string SenderAddress = "torres@torres.mx";
        private const string SenderName = "Torres";
        private const string LocalHost = "localhost";
        private const int LocalPort = 1025;
        private const int SendTimeoutSeconds = 10;
        private const int MatchesPerPage = 10;

        private static readonly TimeSpan _maintenancePeriod = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _uploadIdleLimit = TimeSpan.FromMinutes(1);
        private static readonly byte[] _signingKey = new byte[SessionTokenIssuer.ShortestSigningKeyBytes];
        private static readonly List<MatchCell> _startingFlowerCells = new List<MatchCell>
        {
            new MatchCell { Row = 1, Column = 1 },
            new MatchCell { Row = 1, Column = 6 },
            new MatchCell { Row = 3, Column = 3 },
            new MatchCell { Row = 6, Column = 1 },
            new MatchCell { Row = 6, Column = 6 },
        };

        private readonly ServiceProvider _serviceProvider;

        public ServiceRegistrationTests()
        {
            var services = new ServiceCollection();
            AddSettingValues(services);
            ServiceRegistration.AddRepositories(services, DatabaseSettings.FromConnectionString(UnusedConnectionString, CommandTimeoutSeconds));
            ServiceRegistration.AddGameServices(services);
            _serviceProvider = services.BuildServiceProvider();
        }

        public void Dispose()
        {
            _serviceProvider.Dispose();
        }

        [Theory]
        [InlineData(typeof(ServerStatusService))]
        [InlineData(typeof(AccountService))]
        [InlineData(typeof(RankingService))]
        [InlineData(typeof(GameSessionService))]
        [InlineData(typeof(MaintenanceSupervisor))]
        [InlineData(typeof(RoomStartup))]
        public void Test_GetService_AfterTheRegistration_ResolvesTheService(Type serviceType)
        {
            object? service = _serviceProvider.GetService(serviceType);

            Assert.NotNull(service);
        }

        [Fact]
        public void Test_GetService_AfterTheRegistration_ResolvesThePlayerRepository()
        {
            IPlayerRepository? playerRepository = _serviceProvider.GetService<IPlayerRepository>();

            Assert.NotNull(playerRepository);
        }

        private static void AddSettingValues(ServiceCollection services)
        {
            var emailSettings = new EmailSettings
            {
                SenderAddress = SenderAddress,
                SenderName = SenderName,
                SendTimeoutSeconds = SendTimeoutSeconds,
                Local = new EmailServerSetting { Host = LocalHost, Port = LocalPort },
            };
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton(Random.Shared);
            services.AddSingleton(new MaintenanceTiming(_maintenancePeriod));
            services.AddSingleton(new SessionTokenIssuer(_signingKey, TimeProvider.System));
            services.AddSingleton(new HistoryPaging(MatchesPerPage));
            services.AddSingleton(new StartingBoard(_startingFlowerCells));
            services.AddSingleton(new AvatarUploadTiming(_uploadIdleLimit));
            services.AddSingleton(new AvatarStore(Path.Combine(Path.GetTempPath(), AvatarFolderName)));
            services.AddSingleton<IEmailSender>(emailSettings.CreateSender(null, null));
        }
    }
}

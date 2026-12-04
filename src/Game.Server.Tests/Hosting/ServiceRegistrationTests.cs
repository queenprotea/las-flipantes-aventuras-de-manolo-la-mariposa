using System;
using System.Linq;

using Game.Persistence;
using Game.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class ServiceRegistrationTests
    {
        private const string UnusedConnectionString = "Host=localhost;Port=5432;Database=torres_sin_uso;Username=torres_app";
        private const int CommandTimeoutSeconds = 10;

        private readonly ServiceCollection _services = new ServiceCollection();
        private readonly DatabaseSettings _databaseSettings = DatabaseSettings.FromConnectionString(UnusedConnectionString, CommandTimeoutSeconds);

        [Theory]
        [InlineData(typeof(IPlayerRepository), typeof(PlayerRepository))]
        [InlineData(typeof(IPasswordRecoveryRepository), typeof(PasswordRecoveryRepository))]
        [InlineData(typeof(IRankingRepository), typeof(RankingRepository))]
        [InlineData(typeof(IFriendshipRepository), typeof(FriendshipRepository))]
        [InlineData(typeof(IRoomRecordRepository), typeof(RoomRecordRepository))]
        [InlineData(typeof(IRoomInvitationRepository), typeof(RoomInvitationRepository))]
        [InlineData(typeof(IReportRepository), typeof(ReportRepository))]
        [InlineData(typeof(ISanctionRepository), typeof(SanctionRepository))]
        [InlineData(typeof(SanctionLevelRepository), typeof(SanctionLevelRepository))]
        [InlineData(typeof(ISystemParameterRepository), typeof(SystemParameterRepository))]
        [InlineData(typeof(ITurnLayoutRepository), typeof(TurnLayoutRepository))]
        [InlineData(typeof(IBuildAllowanceRepository), typeof(BuildAllowanceRepository))]
        [InlineData(typeof(IActionCostRepository), typeof(ActionCostRepository))]
        [InlineData(typeof(IMatchRecordRepository), typeof(MatchRecordRepository))]
        [InlineData(typeof(IMatchParticipantRepository), typeof(MatchParticipantRepository))]
        [InlineData(typeof(IMatchStateRepository), typeof(MatchStateRepository))]
        public void Test_AddRepositories_ForEachRepository_RegistersItsImplementation(Type serviceType, Type implementationType)
        {
            ServiceRegistration.AddRepositories(_services, _databaseSettings);

            Type? registeredType = FindRegistration(serviceType)?.ImplementationType;
            Assert.Equal(implementationType, registeredType);
        }

        [Fact]
        public void Test_AddRepositories_WithDatabaseSettings_RegistersTheContextFactory()
        {
            ServiceRegistration.AddRepositories(_services, _databaseSettings);

            ServiceDescriptor? contextFactoryRegistration = FindRegistration(typeof(IDbContextFactory<TorresDbContext>));
            Assert.NotNull(contextFactoryRegistration);
        }

        [Theory]
        [InlineData(typeof(ServerStatusService))]
        [InlineData(typeof(AccountService))]
        [InlineData(typeof(RankingService))]
        [InlineData(typeof(SessionRegistry))]
        [InlineData(typeof(SessionService))]
        [InlineData(typeof(RoomService))]
        [InlineData(typeof(MatchService))]
        [InlineData(typeof(GameSessionService))]
        [InlineData(typeof(MaintenanceSupervisor))]
        [InlineData(typeof(RoomStartup))]
        public void Test_AddGameServices_ForEachService_RegistersOneSharedInstance(Type serviceType)
        {
            ServiceRegistration.AddGameServices(_services);

            ServiceLifetime? registeredLifetime = FindRegistration(serviceType)?.Lifetime;
            Assert.Equal(ServiceLifetime.Singleton, registeredLifetime);
        }

        [Fact]
        public void Test_AddGameServices_ForTheCallerChannel_UsesTheCoreWcfChannel()
        {
            ServiceRegistration.AddGameServices(_services);

            Type? registeredType = FindRegistration(typeof(ICallerChannel))?.ImplementationType;
            Assert.Equal(typeof(CallerChannel), registeredType);
        }

        private ServiceDescriptor? FindRegistration(Type serviceType)
        {
            ServiceDescriptor? registration = _services.SingleOrDefault(descriptor => descriptor.ServiceType == serviceType);

            return registration;
        }
    }
}

using System.Threading.Tasks;

using Game.Contracts;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class ServerStatusServiceFailureTests
    {
        [Fact]
        public async Task Test_GetStatusAsync_WithTheDatabaseDown_ReturnsDatabaseUnavailable()
        {
            var statusService = new ServerStatusService(new FailingPlayerRepository());

            ServerStatus status = await statusService.GetStatusAsync();

            Assert.Equal(ServerStatus.DatabaseUnavailable, status);
        }

        [Fact]
        public async Task Test_GetStatusAsync_WithoutThePlayerTable_ReturnsDatabaseUnavailable()
        {
            var statusService = new ServerStatusService(new FailingPlayerRepository(SampleDatabaseFailures.CreateMissingTable()));

            ServerStatus status = await statusService.GetStatusAsync();

            Assert.Equal(ServerStatus.DatabaseUnavailable, status);
        }
    }
}

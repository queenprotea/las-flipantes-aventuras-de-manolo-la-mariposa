using System.Threading.Tasks;

using CoreWCF;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class RankingServiceFailureTests
    {
        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithoutTheRankingTable_ThrowsFaultException()
        {
            var rankingService = new RankingService(new FailingRankingRepository(SampleDatabaseFailures.CreateMissingTable()));

            await Assert.ThrowsAsync<FaultException>(() => rankingService.GetGlobalRankingAsync());
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithoutPermissionOnTheTable_ThrowsFaultException()
        {
            var rankingService = new RankingService(new FailingRankingRepository(SampleDatabaseFailures.CreatePermissionDenied()));

            await Assert.ThrowsAsync<FaultException>(() => rankingService.GetGlobalRankingAsync());
        }
    }
}

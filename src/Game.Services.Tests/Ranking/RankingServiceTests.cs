using System.Linq;
using System.Threading.Tasks;

using Game.Contracts;
using Game.Persistence;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class RankingServiceTests
    {
        private const int AnaWins = 3;
        private const int BetoWins = 1;

        private readonly RecordingRankingRepository _rankingRepository = new RecordingRankingRepository();
        private readonly RankingService _rankingService;

        public RankingServiceTests()
        {
            _rankingService = new RankingService(_rankingRepository);
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithStoredRankings_ReturnsThemInTheStoredOrder()
        {
            var anaRanking = new PlayerRanking
            {
                PlayerId = SamplePlayers.AnaId,
                Username = SamplePlayers.AnaUsername,
                Wins = AnaWins,
            };
            _rankingRepository.Rankings.Add(anaRanking);
            var betoRanking = new PlayerRanking
            {
                PlayerId = SamplePlayers.BetoId,
                Username = SamplePlayers.BetoUsername,
                Wins = BetoWins,
            };
            _rankingRepository.Rankings.Add(betoRanking);

            GlobalRankingResponse ranking = await _rankingService.GetGlobalRankingAsync();

            Assert.Equal(new string[] { SamplePlayers.AnaUsername, SamplePlayers.BetoUsername }, ranking.Entries.Select(entry => entry.PlayerName));
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithStoredRankings_ReturnsTheWins()
        {
            var anaRanking = new PlayerRanking
            {
                PlayerId = SamplePlayers.AnaId,
                Username = SamplePlayers.AnaUsername,
                Wins = AnaWins,
            };
            _rankingRepository.Rankings.Add(anaRanking);

            GlobalRankingResponse ranking = await _rankingService.GetGlobalRankingAsync();

            Assert.Equal(new int[] { AnaWins }, ranking.Entries.Select(entry => entry.Wins));
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithoutFinishedMatches_ReturnsNoEntries()
        {
            GlobalRankingResponse ranking = await _rankingService.GetGlobalRankingAsync();

            Assert.Empty(ranking.Entries);
        }
    }
}

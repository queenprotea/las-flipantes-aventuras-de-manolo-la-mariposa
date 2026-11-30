using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class RankingRepositoryTests : IAsyncLifetime
    {
        private const int WinnerScore = 30;
        private const int RunnerUpScore = 20;
        private const short FirstPosition = 1;
        private const short SecondPosition = 2;

        private readonly RankingRepository _rankingRepository = new RankingRepository(SampleDatabase.ContextFactory);

        private int _anaId;
        private int _betoId;
        private int _roomId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _anaId = await SampleRecords.AddAnaAsync();
            _betoId = await SampleRecords.AddBetoAsync();
            _roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithAFinishedMatch_PutsTheWinnerFirst()
        {
            int matchId = await SampleRecords.AddFinishedMatchAsync(_roomId, SampleRecords.FarAhead);
            await AddResultsAsync(matchId, _betoId, _anaId);

            List<PlayerRanking> rankings = await _rankingRepository.GetGlobalRankingAsync();

            Assert.Equal(new int[] { _betoId, _anaId }, rankings.Select(ranking => ranking.PlayerId));
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithAnInterruptedMatch_LeavesItOut()
        {
            var interruptedMatch = new MatchRecord { RoomId = _roomId, Status = MatchStatusCodes.Finished, PlayerCount = SampleRecords.TwoPlayers, FinishedAt = SampleRecords.FarAhead, EndReason = MatchEndReasonCodes.Interrupted };
            await SampleRecords.AddAsync(interruptedMatch);
            await AddResultsAsync(interruptedMatch.MatchId, _anaId, _betoId);

            List<PlayerRanking> rankings = await _rankingRepository.GetGlobalRankingAsync();

            Assert.Empty(rankings);
        }

        [Fact]
        public async Task Test_GetGlobalRankingAsync_WithoutMatches_ReturnsEmpty()
        {
            List<PlayerRanking> rankings = await _rankingRepository.GetGlobalRankingAsync();

            Assert.Empty(rankings);
        }

        private static async Task AddResultsAsync(int matchId, int winnerId, int runnerUpId)
        {
            await SampleRecords.AddAsync(new MatchParticipant { MatchId = matchId, SeatNumber = SampleRecords.FirstSeat, PlayerId = winnerId, FinalScore = WinnerScore, FinalPosition = FirstPosition });
            await SampleRecords.AddAsync(new MatchParticipant { MatchId = matchId, SeatNumber = SampleRecords.SecondSeat, PlayerId = runnerUpId, FinalScore = RunnerUpScore, FinalPosition = SecondPosition });
        }
    }
}

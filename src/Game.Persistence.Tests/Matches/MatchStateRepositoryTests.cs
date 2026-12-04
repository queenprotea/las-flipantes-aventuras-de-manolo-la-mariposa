using System.Collections.Generic;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class MatchStateRepositoryTests
    {
        private const int FirstMatchId = 1;
        private const int SecondMatchId = 2;
        private const short FirstRound = 1;
        private const short FirstTurn = 1;
        private const string StateDocument = "<state round=\"1\" />";
        private const int TwoStates = 2;

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly MatchStateRepository _stateRepository;

        public MatchStateRepositoryTests()
        {
            _stateRepository = new MatchStateRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_ListAsync_WithTwoSavedMatches_ListsBoth()
        {
            await _contextFactory.AddAsync(CreateState(FirstMatchId), CreateState(SecondMatchId));

            List<MatchState> savedStates = await _stateRepository.ListAsync();

            Assert.Equal(TwoStates, savedStates.Count);
        }

        [Fact]
        public async Task Test_ListAsync_WithoutSavedMatches_ReturnsEmpty()
        {
            List<MatchState> savedStates = await _stateRepository.ListAsync();

            Assert.Empty(savedStates);
        }

        private static MatchState CreateState(int matchId)
        {
            var matchState = new MatchState
            {
                MatchId = matchId,
                RoundNumber = FirstRound,
                TurnNumber = FirstTurn,
                ActiveSeatNumber = SampleRecords.FirstSeat,
                StateDocument = StateDocument,
                SavedAt = SampleRecords.FirstMoment,
            };

            return matchState;
        }
    }
}

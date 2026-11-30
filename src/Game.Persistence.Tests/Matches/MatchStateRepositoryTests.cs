using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class MatchStateRepositoryTests : IAsyncLifetime
    {
        private const string FirstStateDocument = "<state round=\"1\" />";
        private const string SecondStateDocument = "<state round=\"2\" />";
        private const short FirstRound = 1;
        private const short SecondRound = 2;
        private const short FirstTurn = 1;
        private const int TwoStates = 2;

        private readonly MatchStateRepository _stateRepository = new MatchStateRepository(SampleDatabase.ContextFactory);

        private int _roomId;
        private int _matchId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
            _matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_SaveAsync_OfNewMatch_InsertsIt()
        {
            MatchState savedState = CreateState(_matchId, FirstRound, FirstStateDocument);

            await _stateRepository.SaveAsync(savedState);

            List<MatchState> storedStates = await SampleRecords.ListMatchStatesAsync();
            Assert.Equal(new string[] { FirstStateDocument }, storedStates.Select(storedState => storedState.StateDocument));
        }

        [Fact]
        public async Task Test_SaveAsync_OfSavedMatch_ReplacesTheDocument()
        {
            await SampleRecords.AddAsync(CreateState(_matchId, FirstRound, FirstStateDocument));
            MatchState savedState = CreateState(_matchId, SecondRound, SecondStateDocument);

            await _stateRepository.SaveAsync(savedState);

            List<MatchState> storedStates = await SampleRecords.ListMatchStatesAsync();
            Assert.Equal(new string[] { SecondStateDocument }, storedStates.Select(storedState => storedState.StateDocument));
        }

        [Fact]
        public async Task Test_SaveAsync_OfSavedMatch_StoresTheNewRound()
        {
            await SampleRecords.AddAsync(CreateState(_matchId, FirstRound, FirstStateDocument));
            MatchState savedState = CreateState(_matchId, SecondRound, SecondStateDocument);

            await _stateRepository.SaveAsync(savedState);

            List<MatchState> storedStates = await SampleRecords.ListMatchStatesAsync();
            Assert.Equal(new short[] { SecondRound }, storedStates.Select(storedState => storedState.RoundNumber));
        }

        [Fact]
        public async Task Test_DeleteAsync_OfSavedMatch_RemovesIt()
        {
            await SampleRecords.AddAsync(CreateState(_matchId, FirstRound, FirstStateDocument));

            await _stateRepository.DeleteAsync(_matchId);

            List<MatchState> storedStates = await SampleRecords.ListMatchStatesAsync();
            Assert.Empty(storedStates);
        }

        [Fact]
        public async Task Test_ListAsync_WithTwoMatches_ListsBoth()
        {
            int secondMatchId = await SampleRecords.AddMatchInProgressAsync(_roomId);
            await SampleRecords.AddAsync(CreateState(_matchId, FirstRound, FirstStateDocument));
            await SampleRecords.AddAsync(CreateState(secondMatchId, FirstRound, SecondStateDocument));

            List<MatchState> savedStates = await _stateRepository.ListAsync();

            Assert.Equal(TwoStates, savedStates.Count);
        }

        private static MatchState CreateState(int matchId, short roundNumber, string stateDocument)
        {
            var matchState = new MatchState
            {
                MatchId = matchId,
                RoundNumber = roundNumber,
                TurnNumber = FirstTurn,
                ActiveSeatNumber = SampleRecords.FirstSeat,
                StateDocument = stateDocument,
                SavedAt = SampleRecords.FarAhead,
            };

            return matchState;
        }
    }
}

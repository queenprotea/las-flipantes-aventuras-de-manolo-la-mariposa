using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class MatchParticipantRepositoryTests : IAsyncLifetime
    {
        private const int TwoParticipants = 2;
        private const int WinnerScore = 30;
        private const int RunnerUpScore = 20;
        private const short FirstPosition = 1;
        private const short SecondPosition = 2;

        private static readonly bool[] _withdrawalOfEachSeat = new bool[] { false, true };

        private readonly MatchParticipantRepository _participantRepository = new MatchParticipantRepository(SampleDatabase.ContextFactory);

        private int _anaId;
        private int _betoId;
        private int _roomId;
        private int _matchId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _anaId = await SampleRecords.AddAnaAsync();
            _betoId = await SampleRecords.AddBetoAsync();
            _roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
            _matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_AddAsync_WithTwoSeats_StoresBoth()
        {
            List<MatchParticipant> seatedPlayers = CreateSeatedPlayers(_betoId);

            await _participantRepository.AddAsync(_matchId, seatedPlayers);

            List<MatchParticipant> storedParticipants = await SampleRecords.ListParticipantsAsync(_matchId);
            Assert.Equal(TwoParticipants, storedParticipants.Count);
        }

        [Fact]
        public async Task Test_AddAsync_WithRepeatedPlayer_ThrowsDbUpdateException()
        {
            List<MatchParticipant> seatedPlayers = CreateSeatedPlayers(_anaId);

            await Assert.ThrowsAsync<DbUpdateException>(() => _participantRepository.AddAsync(_matchId, seatedPlayers));
        }

        [Fact]
        public async Task Test_WriteResultsAsync_OfTwoSeats_StoresEveryScore()
        {
            await SeatAnaAndBetoAsync();
            List<MatchParticipant> playerResults = CreatePlayerResults();

            await _participantRepository.WriteResultsAsync(_matchId, playerResults);

            List<MatchParticipant> storedParticipants = await SampleRecords.ListParticipantsAsync(_matchId);
            Assert.Equal(new int?[] { WinnerScore, RunnerUpScore }, storedParticipants.Select(storedParticipant => storedParticipant.FinalScore));
        }

        [Fact]
        public async Task Test_WriteResultsAsync_OfTwoSeats_StoresEveryPosition()
        {
            await SeatAnaAndBetoAsync();
            List<MatchParticipant> playerResults = CreatePlayerResults();

            await _participantRepository.WriteResultsAsync(_matchId, playerResults);

            List<MatchParticipant> storedParticipants = await SampleRecords.ListParticipantsAsync(_matchId);
            Assert.Equal(new short?[] { FirstPosition, SecondPosition }, storedParticipants.Select(storedParticipant => storedParticipant.FinalPosition));
        }

        [Fact]
        public async Task Test_WriteResultsAsync_OfTwoSeats_StoresTheWithdrawal()
        {
            await SeatAnaAndBetoAsync();
            List<MatchParticipant> playerResults = CreatePlayerResults();

            await _participantRepository.WriteResultsAsync(_matchId, playerResults);

            List<MatchParticipant> storedParticipants = await SampleRecords.ListParticipantsAsync(_matchId);
            Assert.Equal(_withdrawalOfEachSeat, storedParticipants.Select(storedParticipant => storedParticipant.WasWithdrawn));
        }

        [Fact]
        public async Task Test_ListByMatchesAsync_WithTwoMatches_ListsBoth()
        {
            int secondMatchId = await SampleRecords.AddMatchInProgressAsync(_roomId);
            await SampleRecords.AddParticipantAsync(_matchId, SampleRecords.FirstSeat, _anaId);
            await SampleRecords.AddParticipantAsync(secondMatchId, SampleRecords.FirstSeat, _anaId);

            List<MatchParticipant> participants = await _participantRepository.ListByMatchesAsync(new int[] { _matchId, secondMatchId });

            Assert.Equal(TwoParticipants, participants.Count);
        }

        private static List<MatchParticipant> CreatePlayerResults()
        {
            var playerResults = new List<MatchParticipant>
            {
                new MatchParticipant { SeatNumber = SampleRecords.FirstSeat, FinalScore = WinnerScore, FinalPosition = FirstPosition },
                new MatchParticipant { SeatNumber = SampleRecords.SecondSeat, FinalScore = RunnerUpScore, FinalPosition = SecondPosition, WasWithdrawn = true },
            };

            return playerResults;
        }

        private List<MatchParticipant> CreateSeatedPlayers(int secondPlayerId)
        {
            var seatedPlayers = new List<MatchParticipant>
            {
                new MatchParticipant { SeatNumber = SampleRecords.FirstSeat, PlayerId = _anaId },
                new MatchParticipant { SeatNumber = SampleRecords.SecondSeat, PlayerId = secondPlayerId },
            };

            return seatedPlayers;
        }

        private async Task SeatAnaAndBetoAsync()
        {
            await SampleRecords.AddParticipantAsync(_matchId, SampleRecords.FirstSeat, _anaId);
            await SampleRecords.AddParticipantAsync(_matchId, SampleRecords.SecondSeat, _betoId);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class MatchParticipantRepositoryTests
    {
        private const int FirstMatchId = 1;
        private const int SecondMatchId = 2;
        private const int ThirdMatchId = 3;
        private const int TwoParticipants = 2;

        private static readonly int[] _anaAndBetoIds = new int[] { SampleRecords.AnaId, SampleRecords.BetoId };
        private static readonly int[] _firstAndSecondMatch = new int[] { FirstMatchId, SecondMatchId };
        private static readonly int?[] _noScores = new int?[] { null, null };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly MatchParticipantRepository _participantRepository;

        public MatchParticipantRepositoryTests()
        {
            _participantRepository = new MatchParticipantRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_AddAsync_WithTwoSeats_StoresBothPlayers()
        {
            List<MatchParticipant> seatedPlayers = CreateSeatedAnaAndBeto();

            await _participantRepository.AddAsync(FirstMatchId, seatedPlayers);

            List<MatchParticipant> storedParticipants = await _contextFactory.ListAsync<MatchParticipant>();
            Assert.Equal(_anaAndBetoIds, storedParticipants.Select(storedParticipant => storedParticipant.PlayerId).Order());
        }

        [Fact]
        public async Task Test_AddAsync_WithTwoSeats_LeavesThemWithoutScore()
        {
            List<MatchParticipant> seatedPlayers = CreateSeatedAnaAndBeto();

            await _participantRepository.AddAsync(FirstMatchId, seatedPlayers);

            List<MatchParticipant> storedParticipants = await _contextFactory.ListAsync<MatchParticipant>();
            Assert.Equal(_noScores, storedParticipants.Select(storedParticipant => storedParticipant.FinalScore));
        }

        [Fact]
        public async Task Test_ListByMatchesAsync_WithTwoMatches_ListsBoth()
        {
            await _contextFactory.AddAsync(
                CreateParticipant(FirstMatchId, SampleRecords.AnaId),
                CreateParticipant(SecondMatchId, SampleRecords.AnaId));

            List<MatchParticipant> participants = await _participantRepository.ListByMatchesAsync(_firstAndSecondMatch);

            Assert.Equal(TwoParticipants, participants.Count);
        }

        [Fact]
        public async Task Test_ListByMatchesAsync_WithParticipantsOfAnotherMatch_LeavesThemOut()
        {
            await _contextFactory.AddAsync(
                CreateParticipant(FirstMatchId, SampleRecords.AnaId),
                CreateParticipant(ThirdMatchId, SampleRecords.BetoId));

            List<MatchParticipant> participants = await _participantRepository.ListByMatchesAsync(_firstAndSecondMatch);

            Assert.Single(participants);
        }

        private static List<MatchParticipant> CreateSeatedAnaAndBeto()
        {
            var seatedPlayers = new List<MatchParticipant>
            {
                new MatchParticipant { SeatNumber = SampleRecords.FirstSeat, PlayerId = SampleRecords.AnaId },
                new MatchParticipant { SeatNumber = SampleRecords.SecondSeat, PlayerId = SampleRecords.BetoId },
            };

            return seatedPlayers;
        }

        private static MatchParticipant CreateParticipant(int matchId, int playerId)
        {
            var participant = new MatchParticipant { MatchId = matchId, SeatNumber = SampleRecords.FirstSeat, PlayerId = playerId };

            return participant;
        }
    }
}

using System.Collections.Generic;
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

        private static readonly int[] _firstAndSecondMatch = new int[] { FirstMatchId, SecondMatchId };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly MatchParticipantRepository _participantRepository;

        public MatchParticipantRepositoryTests()
        {
            _participantRepository = new MatchParticipantRepository(_contextFactory);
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

        private static MatchParticipant CreateParticipant(int matchId, int playerId)
        {
            var participant = new MatchParticipant { MatchId = matchId, SeatNumber = SampleRecords.FirstSeat, PlayerId = playerId };

            return participant;
        }
    }
}

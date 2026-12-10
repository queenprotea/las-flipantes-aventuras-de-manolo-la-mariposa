using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class MatchRecordRepositoryTests
    {
        private const int FirstMatchId = 1;
        private const int SecondMatchId = 2;
        private const int ThirdMatchId = 3;
        private const int TwoMatches = 2;
        private const int NoMatches = 0;
        private const int NoneSkipped = 0;
        private const int OneSkipped = 1;
        private const int PageOfOne = 1;
        private const int PageOfThree = 3;

        private static readonly int[] _secondMatchOnly = new int[] { SecondMatchId };
        private static readonly int[] _firstMatchOnly = new int[] { FirstMatchId };
        private static readonly int[] _secondThenFirst = new int[] { SecondMatchId, FirstMatchId };
        private static readonly int[] _firstAndThird = new int[] { FirstMatchId, ThirdMatchId };
        private static readonly int[] _anaAndBetoIds = new int[] { SampleRecords.AnaId, SampleRecords.BetoId };
        private static readonly int?[] _noScores = new int?[] { null, null };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly MatchRecordRepository _matchRecordRepository;

        public MatchRecordRepositoryTests()
        {
            _matchRecordRepository = new MatchRecordRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_CreateWithParticipantsAsync_ForARoom_LeavesItInProgress()
        {
            await _matchRecordRepository.CreateWithParticipantsAsync(SampleRecords.FirstRoomId, SampleRecords.TwoPlayers, CreateSeatedAnaAndBeto());

            List<MatchRecord> storedMatches = await _contextFactory.ListAsync<MatchRecord>();
            MatchRecord storedMatch = storedMatches.Single();
            Assert.Equal(MatchStatusCodes.InProgress, storedMatch.Status);
        }

        [Fact]
        public async Task Test_CreateWithParticipantsAsync_ForARoom_StoresThePlayerCount()
        {
            await _matchRecordRepository.CreateWithParticipantsAsync(SampleRecords.FirstRoomId, SampleRecords.TwoPlayers, CreateSeatedAnaAndBeto());

            List<MatchRecord> storedMatches = await _contextFactory.ListAsync<MatchRecord>();
            MatchRecord storedMatch = storedMatches.Single();
            Assert.Equal(SampleRecords.TwoPlayers, storedMatch.PlayerCount);
        }

        [Fact]
        public async Task Test_CreateWithParticipantsAsync_WithTwoSeats_StoresBothPlayers()
        {
            await _matchRecordRepository.CreateWithParticipantsAsync(SampleRecords.FirstRoomId, SampleRecords.TwoPlayers, CreateSeatedAnaAndBeto());

            List<MatchParticipant> storedParticipants = await _contextFactory.ListAsync<MatchParticipant>();
            Assert.Equal(_anaAndBetoIds, storedParticipants.Select(storedParticipant => storedParticipant.PlayerId).Order());
        }

        [Fact]
        public async Task Test_CreateWithParticipantsAsync_WithTwoSeats_LinksThemToTheNewMatch()
        {
            int createdMatchId = await _matchRecordRepository.CreateWithParticipantsAsync(SampleRecords.FirstRoomId, SampleRecords.TwoPlayers, CreateSeatedAnaAndBeto());

            List<MatchParticipant> storedParticipants = await _contextFactory.ListAsync<MatchParticipant>();
            int[] createdMatchOnly = new int[] { createdMatchId };
            Assert.Equal(createdMatchOnly, storedParticipants.Select(storedParticipant => storedParticipant.MatchId).Distinct());
        }

        [Fact]
        public async Task Test_CreateWithParticipantsAsync_WithTwoSeats_LeavesThemWithoutScore()
        {
            await _matchRecordRepository.CreateWithParticipantsAsync(SampleRecords.FirstRoomId, SampleRecords.TwoPlayers, CreateSeatedAnaAndBeto());

            List<MatchParticipant> storedParticipants = await _contextFactory.ListAsync<MatchParticipant>();
            Assert.Equal(_noScores, storedParticipants.Select(storedParticipant => storedParticipant.FinalScore));
        }

        [Fact]
        public async Task Test_CountFinishedByPlayerAsync_WithFinishedAndInProgress_CountsOnlyFinished()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));
            await AddMatchOfAnaAsync(CreateFinishedMatch(SecondMatchId, SampleRecords.SecondMoment));
            await AddMatchOfAnaAsync(CreateMatchInProgress(ThirdMatchId));

            int finishedCount = await _matchRecordRepository.CountFinishedByPlayerAsync(SampleRecords.AnaId);

            Assert.Equal(TwoMatches, finishedCount);
        }

        [Fact]
        public async Task Test_CountFinishedByPlayerAsync_OfPlayerWhoDidNotPlay_ReturnsZero()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));

            int finishedCount = await _matchRecordRepository.CountFinishedByPlayerAsync(SampleRecords.BetoId);

            Assert.Equal(NoMatches, finishedCount);
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_FirstPage_StartsWithTheLatest()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));
            await AddMatchOfAnaAsync(CreateFinishedMatch(SecondMatchId, SampleRecords.SecondMoment));

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(SampleRecords.AnaId, NoneSkipped, PageOfOne);

            Assert.Equal(_secondMatchOnly, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_SecondPage_SkipsTheFirstPage()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));
            await AddMatchOfAnaAsync(CreateFinishedMatch(SecondMatchId, SampleRecords.SecondMoment));

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(SampleRecords.AnaId, OneSkipped, PageOfOne);

            Assert.Equal(_firstMatchOnly, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_WithSameFinishTime_SortsByIdDescending()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));
            await AddMatchOfAnaAsync(CreateFinishedMatch(SecondMatchId, SampleRecords.FirstMoment));

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(SampleRecords.AnaId, NoneSkipped, PageOfThree);

            Assert.Equal(_secondThenFirst, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_WithMatchInProgress_LeavesItOut()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));
            await AddMatchOfAnaAsync(CreateMatchInProgress(SecondMatchId));

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(SampleRecords.AnaId, NoneSkipped, PageOfThree);

            Assert.Equal(_firstMatchOnly, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_FindFinishedAsync_OfFinishedMatch_ReturnsIt()
        {
            await _contextFactory.AddAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));

            MatchRecord? finishedMatch = await _matchRecordRepository.FindFinishedAsync(FirstMatchId);

            Assert.Equal(FirstMatchId, finishedMatch?.MatchId);
        }

        [Fact]
        public async Task Test_FindFinishedAsync_OfMatchInProgress_ReturnsNull()
        {
            await _contextFactory.AddAsync(CreateMatchInProgress(FirstMatchId));

            MatchRecord? finishedMatch = await _matchRecordRepository.FindFinishedAsync(FirstMatchId);

            Assert.Null(finishedMatch);
        }

        [Fact]
        public async Task Test_ListInProgressIdsAsync_WithAFinishedMatch_ListsOnlyThoseInProgress()
        {
            await _contextFactory.AddAsync(
                CreateMatchInProgress(ThirdMatchId),
                CreateFinishedMatch(SecondMatchId, SampleRecords.FirstMoment),
                CreateMatchInProgress(FirstMatchId));

            List<int> inProgressIds = await _matchRecordRepository.ListInProgressIdsAsync();

            Assert.Equal(_firstAndThird, inProgressIds);
        }

        [Fact]
        public async Task Test_HasInProgressByPlayerAsync_WhilePlaying_ReturnsTrue()
        {
            await AddMatchOfAnaAsync(CreateMatchInProgress(FirstMatchId));

            bool hasMatchInProgress = await _matchRecordRepository.HasInProgressByPlayerAsync(SampleRecords.AnaId);

            Assert.True(hasMatchInProgress);
        }

        [Fact]
        public async Task Test_HasInProgressByPlayerAsync_AfterTheEnd_ReturnsFalse()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));

            bool hasMatchInProgress = await _matchRecordRepository.HasInProgressByPlayerAsync(SampleRecords.AnaId);

            Assert.False(hasMatchInProgress);
        }

        [Fact]
        public async Task Test_ListIdsByPlayerAsync_WithFinishedAndInProgress_ListsBoth()
        {
            await AddMatchOfAnaAsync(CreateFinishedMatch(FirstMatchId, SampleRecords.FirstMoment));
            await AddMatchOfAnaAsync(CreateMatchInProgress(SecondMatchId));

            List<int> playedMatchIds = await _matchRecordRepository.ListIdsByPlayerAsync(SampleRecords.AnaId);

            Assert.Equal(TwoMatches, playedMatchIds.Count);
        }

        private static MatchRecord CreateFinishedMatch(int matchId, DateTime finishedAt)
        {
            var finishedMatch = new MatchRecord
            {
                MatchId = matchId,
                RoomId = SampleRecords.FirstRoomId,
                Status = MatchStatusCodes.Finished,
                PlayerCount = SampleRecords.TwoPlayers,
                StartedAt = SampleRecords.FirstMoment,
                FinishedAt = finishedAt,
                EndReason = MatchEndReasonCodes.Completed,
            };

            return finishedMatch;
        }

        private static MatchRecord CreateMatchInProgress(int matchId)
        {
            var matchInProgress = new MatchRecord
            {
                MatchId = matchId,
                RoomId = SampleRecords.FirstRoomId,
                Status = MatchStatusCodes.InProgress,
                PlayerCount = SampleRecords.TwoPlayers,
                StartedAt = SampleRecords.FirstMoment,
            };

            return matchInProgress;
        }

        private async Task AddMatchOfAnaAsync(MatchRecord match)
        {
            await _contextFactory.AddAsync(match);
            await _contextFactory.AddAsync(new MatchParticipant { MatchId = match.MatchId, SeatNumber = SampleRecords.FirstSeat, PlayerId = SampleRecords.AnaId });
        }

        private static List<MatchParticipant> CreateSeatedAnaAndBeto()
        {
            var seatedPlayers = new List<MatchParticipant>
            {
                new MatchParticipant
                {
                    SeatNumber = SampleRecords.FirstSeat,
                    PlayerId = SampleRecords.AnaId,
                },
                new MatchParticipant
                {
                    SeatNumber = SampleRecords.SecondSeat,
                    PlayerId = SampleRecords.BetoId,
                },
            };

            return seatedPlayers;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class MatchRecordRepositoryTests : IAsyncLifetime
    {
        private const int TwoMatches = 2;
        private const int OneMatch = 1;
        private const int NoMatches = 0;
        private const int NoneSkipped = 0;
        private const int OneSkipped = 1;
        private const int PageOfOne = 1;
        private const int PageOfTwo = 2;

        private readonly MatchRecordRepository _matchRecordRepository = new MatchRecordRepository(SampleDatabase.ContextFactory);

        private int _anaId;
        private int _roomId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _anaId = await SampleRecords.AddAnaAsync();
            _roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_CreateAsync_ForRoom_LeavesItInProgress()
        {
            int matchId = await _matchRecordRepository.CreateAsync(_roomId, SampleRecords.TwoPlayers);

            MatchRecord? createdMatch = await SampleRecords.FindMatchAsync(matchId);
            Assert.Equal(MatchStatusCodes.InProgress, createdMatch?.Status);
        }

        [Fact]
        public async Task Test_CreateAsync_ForRoom_StoresThePlayerCount()
        {
            int matchId = await _matchRecordRepository.CreateAsync(_roomId, SampleRecords.TwoPlayers);

            MatchRecord? createdMatch = await SampleRecords.FindMatchAsync(matchId);
            Assert.Equal(SampleRecords.TwoPlayers, createdMatch?.PlayerCount);
        }

        [Fact]
        public async Task Test_FinishAsync_OfMatchInProgress_MarksItFinished()
        {
            int matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);

            await _matchRecordRepository.FinishAsync(matchId, MatchEndReasonCodes.Abandoned, SampleRecords.FarAhead);

            MatchRecord? finishedMatch = await SampleRecords.FindMatchAsync(matchId);
            Assert.Equal(MatchStatusCodes.Finished, finishedMatch?.Status);
        }

        [Fact]
        public async Task Test_FinishAsync_OfMatchInProgress_StoresTheEndReason()
        {
            int matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);

            await _matchRecordRepository.FinishAsync(matchId, MatchEndReasonCodes.Abandoned, SampleRecords.FarAhead);

            MatchRecord? finishedMatch = await SampleRecords.FindMatchAsync(matchId);
            Assert.Equal(MatchEndReasonCodes.Abandoned, finishedMatch?.EndReason);
        }

        [Fact]
        public async Task Test_FinishAsync_OfFinishedMatch_KeepsTheFirstEnd()
        {
            int matchId = await SampleRecords.AddFinishedMatchAsync(_roomId, SampleRecords.FarAhead);

            await _matchRecordRepository.FinishAsync(matchId, MatchEndReasonCodes.Abandoned, SampleRecords.LaterFarAhead);

            MatchRecord? finishedMatch = await SampleRecords.FindMatchAsync(matchId);
            Assert.Equal(MatchEndReasonCodes.Completed, finishedMatch?.EndReason);
        }

        [Fact]
        public async Task Test_CountFinishedByPlayerAsync_WithTwoFinishedAndOneInProgress_ReturnsTwo()
        {
            await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);
            await AddFinishedMatchOfAnaAsync(SampleRecords.LaterFarAhead);
            await AddMatchInProgressOfAnaAsync();

            int finishedCount = await _matchRecordRepository.CountFinishedByPlayerAsync(_anaId);

            Assert.Equal(TwoMatches, finishedCount);
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_FirstPage_StartsWithTheLatest()
        {
            await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);
            int latestMatchId = await AddFinishedMatchOfAnaAsync(SampleRecords.LaterFarAhead);

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(_anaId, NoneSkipped, PageOfOne);

            Assert.Equal(new int[] { latestMatchId }, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_SecondPage_SkipsTheFirstPage()
        {
            int earliestMatchId = await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);
            await AddFinishedMatchOfAnaAsync(SampleRecords.LaterFarAhead);

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(_anaId, OneSkipped, PageOfOne);

            Assert.Equal(new int[] { earliestMatchId }, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_ListFinishedPageByPlayerAsync_WithSameFinishTime_SortsByIdDescending()
        {
            int firstMatchId = await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);
            int secondMatchId = await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);

            List<MatchRecord> pageMatches = await _matchRecordRepository.ListFinishedPageByPlayerAsync(_anaId, NoneSkipped, PageOfTwo);

            Assert.Equal(new int[] { secondMatchId, firstMatchId }, pageMatches.Select(pageMatch => pageMatch.MatchId));
        }

        [Fact]
        public async Task Test_FindFinishedAsync_OfFinishedMatch_ReturnsIt()
        {
            int matchId = await SampleRecords.AddFinishedMatchAsync(_roomId, SampleRecords.FarAhead);

            MatchRecord? finishedMatch = await _matchRecordRepository.FindFinishedAsync(matchId);

            Assert.Equal(matchId, finishedMatch?.MatchId);
        }

        [Fact]
        public async Task Test_FindFinishedAsync_OfMatchInProgress_ReturnsNull()
        {
            int matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);

            MatchRecord? finishedMatch = await _matchRecordRepository.FindFinishedAsync(matchId);

            Assert.Null(finishedMatch);
        }

        [Fact]
        public async Task Test_ListInProgressIdsAsync_WithAFinishedMatch_ListsOnlyThoseInProgress()
        {
            int firstMatchId = await SampleRecords.AddMatchInProgressAsync(_roomId);
            await SampleRecords.AddFinishedMatchAsync(_roomId, SampleRecords.FarAhead);
            int secondMatchId = await SampleRecords.AddMatchInProgressAsync(_roomId);

            List<int> inProgressIds = await _matchRecordRepository.ListInProgressIdsAsync();

            Assert.Equal(new int[] { firstMatchId, secondMatchId }, inProgressIds);
        }

        [Fact]
        public async Task Test_HasInProgressByPlayerAsync_WhilePlaying_ReturnsTrue()
        {
            await AddMatchInProgressOfAnaAsync();

            bool hasMatchInProgress = await _matchRecordRepository.HasInProgressByPlayerAsync(_anaId);

            Assert.True(hasMatchInProgress);
        }

        [Fact]
        public async Task Test_HasInProgressByPlayerAsync_AfterTheEnd_ReturnsFalse()
        {
            await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);

            bool hasMatchInProgress = await _matchRecordRepository.HasInProgressByPlayerAsync(_anaId);

            Assert.False(hasMatchInProgress);
        }

        [Fact]
        public async Task Test_ListIdsByPlayerAsync_WithFinishedAndInProgress_ListsBoth()
        {
            await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);
            await AddMatchInProgressOfAnaAsync();

            List<int> playedMatchIds = await _matchRecordRepository.ListIdsByPlayerAsync(_anaId);

            Assert.Equal(TwoMatches, playedMatchIds.Count);
        }

        [Fact]
        public async Task Test_DeleteFinishedWithoutParticipantsAsync_OfEmptyFinishedMatch_ReturnsOne()
        {
            int matchId = await SampleRecords.AddFinishedMatchAsync(_roomId, SampleRecords.FarAhead);

            int removedCount = await _matchRecordRepository.DeleteFinishedWithoutParticipantsAsync(new int[] { matchId });

            Assert.Equal(OneMatch, removedCount);
        }

        [Fact]
        public async Task Test_DeleteFinishedWithoutParticipantsAsync_OfMatchWithParticipants_ReturnsZero()
        {
            int matchId = await AddFinishedMatchOfAnaAsync(SampleRecords.FarAhead);

            int removedCount = await _matchRecordRepository.DeleteFinishedWithoutParticipantsAsync(new int[] { matchId });

            Assert.Equal(NoMatches, removedCount);
        }

        [Fact]
        public async Task Test_DeleteFinishedWithoutParticipantsAsync_OfMatchInProgress_ReturnsZero()
        {
            int matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);

            int removedCount = await _matchRecordRepository.DeleteFinishedWithoutParticipantsAsync(new int[] { matchId });

            Assert.Equal(NoMatches, removedCount);
        }

        private async Task<int> AddFinishedMatchOfAnaAsync(DateTime finishedAt)
        {
            int matchId = await SampleRecords.AddFinishedMatchAsync(_roomId, finishedAt);
            await SampleRecords.AddParticipantAsync(matchId, SampleRecords.FirstSeat, _anaId);

            return matchId;
        }

        private async Task AddMatchInProgressOfAnaAsync()
        {
            int matchId = await SampleRecords.AddMatchInProgressAsync(_roomId);
            await SampleRecords.AddParticipantAsync(matchId, SampleRecords.FirstSeat, _anaId);
        }
    }
}

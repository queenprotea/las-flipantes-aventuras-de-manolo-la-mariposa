using System;
using System.Linq;
using System.Threading.Tasks;

using Game.Persistence;

using log4net.Core;

using Microsoft.Extensions.Time.Testing;

using Npgsql;

using Xunit;

namespace Game.Match.Tests
{
    public sealed class MatchRecordWriterTests
    {
        private const string FailureMessage = "The test database is down.";
        private const string Severity = "ERROR";
        private const string EndReason = "finished";
        private const int RetriedMatchId = 9101;
        private const int RejectedMatchId = 9102;
        private const int WaitingMatchId = 9103;
        private const int CheckpointMatchId = 9104;
        private const int MissingFinishMatchId = 9105;
        private const int MissingCheckpointMatchId = 9106;
        private const int ReturningMatchId = 9107;
        private const int BusyMatchId = 9108;
        private const int CoalescedMatchId = 9109;
        private const int UnrecordedMatchId = 9110;
        private const short FirstRound = 1;
        private const short SecondRound = 2;
        private const int OneAttempt = 1;
        private const int OneEvent = 1;
        private const int NoEvents = 0;
        private const string MissingFinishText = "Match 9105 is not in progress";
        private const string UnrecordedText = "Match 9110 was recorded";
        private const string MissingCheckpointText = "Match 9106 is not in the database";
        private const string ResumedText = "The state of match 9107 is being saved again";

        private static readonly int[] _retriedOnly = new int[] { RetriedMatchId };
        private static readonly int[] _checkpointOnly = new int[] { CheckpointMatchId };
        private static readonly short[] _secondRoundOnly = new short[] { SecondRound };

        private readonly FakeTimeProvider _fakeTimeProvider = new FakeTimeProvider();
        private readonly RecordingMatchRecordRepository _recordRepository = new RecordingMatchRecordRepository();
        private readonly RecordingMatchStateRepository _stateRepository = new RecordingMatchStateRepository();
        private readonly MatchRecordWriter _writer;

        public MatchRecordWriterTests()
        {
            SampleLogs.StartRecording();
            _writer = new MatchRecordWriter(new MatchRepositories(_recordRepository, new RecordingMatchParticipantRepository(), _stateRepository), _fakeTimeProvider);
        }

        [Fact]
        public async Task Test_FinishWritingAsync_AfterATransientFailure_WritesTheResult()
        {
            _recordRepository.FailNextFinish(CreateTransientFailure());
            _writer.RecordFinish(RetriedMatchId, EndReason, Array.Empty<MatchParticipant>());
            await _recordRepository.FirstFinishAttempt.WaitAsync(SampleMatches.RecordWaitLimit);

            await _writer.FinishWritingAsync();

            Assert.Equal(_retriedOnly, _recordRepository.FinishedMatchIds);
        }

        [Fact]
        public async Task Test_FinishWritingAsync_AfterAPermanentFailure_DoesNotTryAgain()
        {
            _recordRepository.FailNextFinish(CreatePermanentFailure());
            _writer.RecordFinish(RejectedMatchId, EndReason, Array.Empty<MatchParticipant>());
            await _recordRepository.FirstFinishAttempt.WaitAsync(SampleMatches.RecordWaitLimit);

            await _writer.FinishWritingAsync();

            Assert.Equal(OneAttempt, _recordRepository.FinishAttemptCount);
        }

        [Fact]
        public async Task Test_RecordCheckpoint_WhileAResultWaitsToBeRetried_SavesTheState()
        {
            _recordRepository.FailNextFinish(CreateTransientFailure());
            _writer.RecordFinish(WaitingMatchId, EndReason, Array.Empty<MatchParticipant>());
            await _recordRepository.FirstFinishAttempt.WaitAsync(SampleMatches.RecordWaitLimit);

            _writer.RecordCheckpoint(CheckpointMatchId, CreateCheckpoint(FirstRound));
            await _stateRepository.FirstSave.WaitAsync(SampleMatches.RecordWaitLimit);

            Assert.Equal(_checkpointOnly, _stateRepository.SavedStates.Select(savedState => savedState.MatchId));
        }

        [Fact]
        public async Task Test_FinishWritingAsync_OfAMatchMissingInTheDatabase_LogsOneWarning()
        {
            _recordRepository.LoseTheMatches();
            _writer.RecordFinish(MissingFinishMatchId, EndReason, Array.Empty<MatchParticipant>());

            await _writer.FinishWritingAsync();

            int warningCount = SampleLogs.CountEvents(Level.Warn, MissingFinishText);
            Assert.Equal(OneEvent, warningCount);
        }

        [Fact]
        public async Task Test_FinishWritingAsync_OfAMatchMissingInTheDatabase_DoesNotLogItAsRecorded()
        {
            _recordRepository.LoseTheMatches();
            _writer.RecordFinish(UnrecordedMatchId, EndReason, Array.Empty<MatchParticipant>());

            await _writer.FinishWritingAsync();

            int recordedCount = SampleLogs.CountEvents(Level.Info, UnrecordedText);
            Assert.Equal(NoEvents, recordedCount);
        }

        [Fact]
        public async Task Test_RecordCheckpoint_TwiceForAMissingMatch_LogsOneWarning()
        {
            _stateRepository.ChangeMatchStored(false);
            _writer.RecordCheckpoint(MissingCheckpointMatchId, CreateCheckpoint(FirstRound));
            await _stateRepository.FirstSaveAttempt.WaitAsync(SampleMatches.RecordWaitLimit);

            _writer.RecordCheckpoint(MissingCheckpointMatchId, CreateCheckpoint(SecondRound));
            await _writer.FinishWritingAsync();

            int warningCount = SampleLogs.CountEvents(Level.Warn, MissingCheckpointText);
            Assert.Equal(OneEvent, warningCount);
        }

        [Fact]
        public async Task Test_RecordCheckpoint_AfterTheMatchIsStoredAgain_LogsThatSavingResumed()
        {
            _stateRepository.ChangeMatchStored(false);
            _writer.RecordCheckpoint(ReturningMatchId, CreateCheckpoint(FirstRound));
            await _stateRepository.FirstSaveAttempt.WaitAsync(SampleMatches.RecordWaitLimit);
            _stateRepository.ChangeMatchStored(true);

            _writer.RecordCheckpoint(ReturningMatchId, CreateCheckpoint(SecondRound));
            await _writer.FinishWritingAsync();

            int resumedCount = SampleLogs.CountEvents(Level.Info, ResumedText);
            Assert.Equal(OneEvent, resumedCount);
        }

        [Fact]
        public async Task Test_RecordCheckpoint_TwiceWhileTheWriterIsBusy_SavesOnlyTheNewest()
        {
            _recordRepository.HoldFinishes();
            _writer.RecordFinish(BusyMatchId, EndReason, Array.Empty<MatchParticipant>());
            await _recordRepository.FirstFinishAttempt.WaitAsync(SampleMatches.RecordWaitLimit);
            _writer.RecordCheckpoint(CoalescedMatchId, CreateCheckpoint(FirstRound));

            _writer.RecordCheckpoint(CoalescedMatchId, CreateCheckpoint(SecondRound));
            _recordRepository.ReleaseFinishes();
            await _writer.FinishWritingAsync();

            Assert.Equal(_secondRoundOnly, _stateRepository.SavedStates.Select(savedState => savedState.RoundNumber));
        }

        private static NpgsqlException CreateTransientFailure()
        {
            var transientFailure = new NpgsqlException(FailureMessage, new TimeoutException(FailureMessage));

            return transientFailure;
        }

        private static PostgresException CreatePermanentFailure()
        {
            var permanentFailure = new PostgresException(FailureMessage, Severity, Severity, PostgresErrorCodes.UndefinedTable);

            return permanentFailure;
        }

        private static MatchCheckpoint CreateCheckpoint(short roundNumber)
        {
            var checkpoint = new MatchCheckpoint
            {
                RoomCode = SampleMatches.RoomCode,
                RoundNumber = roundNumber,
                TurnRoundNumber = FirstRound,
                ActiveSeatNumber = SampleMatches.SeatNumberOne,
            };

            return checkpoint;
        }
    }
}

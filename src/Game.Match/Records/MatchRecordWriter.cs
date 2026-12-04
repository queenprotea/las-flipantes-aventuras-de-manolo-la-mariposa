using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Channels;
using System.Threading.Tasks;

using Game.Persistence;

using log4net;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Game.Match
{
    internal sealed class MatchRecordWriter
    {
        private const string FinishWrittenMessage = "Match {0} was recorded as {1}.";
        private const string FinishRetriedMessage = "The result of match {0} could not be written; it is tried again until the database answers.";
        private const string FinishNotWrittenMessage = "The result of match {0} could not be written before the server stopped; the match stays in progress in the database.";
        private const int FinishRetrySeconds = 5;
        private const string CheckpointNotWrittenMessage = "The state of match {0} could not be saved; after a server restart the match would go on from an older step.";

        private static readonly ILog _log = LogManager.GetLogger(typeof(MatchRecordWriter));
        private static readonly TimeSpan _finishRetryDelay = TimeSpan.FromSeconds(FinishRetrySeconds);

        private readonly Channel<PendingRecordWrite> _pendingWrites = Channel.CreateUnbounded<PendingRecordWrite>(new UnboundedChannelOptions { SingleReader = true });
        private readonly IMatchRecordRepository _matchRecordRepository;
        private readonly IMatchParticipantRepository _matchParticipantRepository;
        private readonly IMatchStateRepository _matchStateRepository;
        private readonly TimeProvider _timeProvider;
        private readonly TaskCompletionSource _writingStopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Task _writerTask;

        internal MatchRecordWriter(MatchRepositories matchRepositories, TimeProvider timeProvider)
        {
            _matchRecordRepository = matchRepositories.MatchRecordRepository;
            _matchParticipantRepository = matchRepositories.MatchParticipantRepository;
            _matchStateRepository = matchRepositories.MatchStateRepository;
            _timeProvider = timeProvider;
            _writerTask = Task.Run(WritePendingAsync);
        }

        internal void RecordFinish(int matchId, string endReason, IReadOnlyList<MatchParticipant> playerResults)
        {
            var finishedMatch = new FinishedMatchRecord(matchId, endReason, _timeProvider.GetUtcNow().UtcDateTime, playerResults);
            _pendingWrites.Writer.TryWrite(new PendingRecordWrite(finishedMatch, null));
        }

        internal void RecordCheckpoint(int matchId, MatchCheckpoint checkpoint)
        {
            var savedState = new MatchState
            {
                MatchId = matchId,
                RoundNumber = (short)checkpoint.RoundNumber,
                TurnNumber = (short)checkpoint.TurnRoundNumber,
                ActiveSeatNumber = (short)checkpoint.ActiveSeatNumber,
                StateDocument = MatchCheckpointDocument.Write(checkpoint),
                SavedAt = _timeProvider.GetUtcNow().UtcDateTime,
            };
            _pendingWrites.Writer.TryWrite(new PendingRecordWrite(null, savedState));
        }

        internal Task FinishWritingAsync()
        {
            _pendingWrites.Writer.TryComplete();
            _writingStopped.TrySetResult();
            Task pendingWriting = _writerTask;

            return pendingWriting;
        }

        private async Task WritePendingAsync()
        {
            await foreach (PendingRecordWrite pendingWrite in _pendingWrites.Reader.ReadAllAsync())
            {
                if (pendingWrite.FinishedMatch is FinishedMatchRecord finishedMatch)
                {
                    await WriteFinishAsync(finishedMatch);
                }
                else if (pendingWrite.SavedState is MatchState savedState)
                {
                    await WriteCheckpointAsync(savedState);
                }
            }
        }

        private async Task WriteFinishAsync(FinishedMatchRecord finishedMatch)
        {
            bool mustRetry;
            do
            {
                bool isLastAttempt = _writingStopped.Task.IsCompleted;
                bool isWritten = await AttemptToWriteFinishAsync(finishedMatch, isLastAttempt);
                mustRetry = !isWritten && !isLastAttempt;
                if (mustRetry)
                {
                    await Task.WhenAny(Task.Delay(_finishRetryDelay, _timeProvider), _writingStopped.Task);
                }
            } while (mustRetry);
        }

        private async Task<bool> AttemptToWriteFinishAsync(FinishedMatchRecord finishedMatch, bool isLastAttempt)
        {
            bool isWritten = false;
            try
            {
                await _matchParticipantRepository.WriteResultsAsync(finishedMatch.MatchId, finishedMatch.PlayerResults);
                await _matchRecordRepository.FinishAsync(finishedMatch.MatchId, finishedMatch.EndReason, finishedMatch.FinishedAt);
                await _matchStateRepository.DeleteAsync(finishedMatch.MatchId);
                _log.InfoFormat(CultureInfo.InvariantCulture, FinishWrittenMessage, finishedMatch.MatchId, finishedMatch.EndReason);
                isWritten = true;
            }
            catch (NpgsqlException exception)
            {
                LogFinishFailure(finishedMatch.MatchId, isLastAttempt, exception);
            }
            catch (DbUpdateException exception)
            {
                LogFinishFailure(finishedMatch.MatchId, isLastAttempt, exception);
            }

            return isWritten;
        }

        private async Task WriteCheckpointAsync(MatchState savedState)
        {
            try
            {
                await _matchStateRepository.SaveAsync(savedState);
            }
            catch (NpgsqlException exception)
            {
                LogWriteFailure(CheckpointNotWrittenMessage, savedState.MatchId, exception);
            }
            catch (DbUpdateException exception)
            {
                LogWriteFailure(CheckpointNotWrittenMessage, savedState.MatchId, exception);
            }
        }

        private static void LogWriteFailure(string failureMessage, int matchId, Exception exception)
        {
            _log.Error(string.Format(CultureInfo.InvariantCulture, failureMessage, matchId), exception);
        }

        private static void LogFinishFailure(int matchId, bool isLastAttempt, Exception exception)
        {
            if (isLastAttempt)
            {
                LogWriteFailure(FinishNotWrittenMessage, matchId, exception);
            }
            else
            {
                _log.Warn(string.Format(CultureInfo.InvariantCulture, FinishRetriedMessage, matchId), exception);
            }
        }
    }
}

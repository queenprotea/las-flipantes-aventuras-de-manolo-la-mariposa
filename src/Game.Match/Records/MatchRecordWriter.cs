using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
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
        private const string FinishMissingMessage = "Match {0} is not in progress in the database; its result was not recorded.";
        private const string FinishRetriedMessage = "The result of match {0} could not be written; it is tried again every {1} seconds, up to {2} attempts.";
        private const string FinishAbandonedMessage = "The result of match {0} could not be written after {1} attempts; the match stays in progress in the database and the next start up records it as interrupted.";
        private const string FinishRejectedMessage = "The database rejected the result of match {0}; it is not tried again and the match stays in progress in the database.";
        private const string FinishNotWrittenMessage = "The result of match {0} could not be written before the server stopped; the match stays in progress in the database.";
        private const string CheckpointFailedMessage = "The state of match {0} could not be saved; after a server restart the match would go on from an older step. Further failures of this match are not logged until a state is saved again.";
        private const string CheckpointMatchMissingMessage = "Match {0} is not in the database; its state is not being saved. Further failures of this match are not logged until a state is saved again.";
        private const string CheckpointResumedMessage = "The state of match {0} is being saved again.";
        private const int FinishRetrySeconds = 5;
        private const int MostFinishAttempts = 12;
        private const int FirstAttempt = 1;

        private static readonly ILog _log = LogManager.GetLogger(typeof(MatchRecordWriter));
        private static readonly TimeSpan _finishRetryDelay = TimeSpan.FromSeconds(FinishRetrySeconds);

        private readonly Channel<PendingRecordWrite> _pendingWrites = Channel.CreateUnbounded<PendingRecordWrite>(new UnboundedChannelOptions { SingleReader = true });
        private readonly Lock _pendingLock = new Lock();
        private readonly Dictionary<int, MatchState> _pendingCheckpointsByMatchId = new Dictionary<int, MatchState>();
        private readonly List<Task> _finishRetries = new List<Task>();
        private readonly HashSet<int> _failingCheckpointMatchIds = new HashSet<int>();
        private readonly IMatchRecordRepository _matchRecordRepository;
        private readonly IMatchStateRepository _matchStateRepository;
        private readonly TimeProvider _timeProvider;
        private readonly TaskCompletionSource _writingStopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Task _writerTask;

        internal MatchRecordWriter(MatchRepositories matchRepositories, TimeProvider timeProvider)
        {
            _matchRecordRepository = matchRepositories.MatchRecordRepository;
            _matchStateRepository = matchRepositories.MatchStateRepository;
            _timeProvider = timeProvider;
            _writerTask = Task.Run(WritePendingAsync);
        }

        internal void RecordFinish(int matchId, string endReason, IReadOnlyList<MatchParticipant> playerResults)
        {
            var matchFinish = new MatchFinish(matchId, endReason, _timeProvider.GetUtcNow().UtcDateTime, playerResults);
            lock (_pendingLock)
            {
                _pendingCheckpointsByMatchId.Remove(matchId);
            }

            _pendingWrites.Writer.TryWrite(new PendingRecordWrite(matchFinish, null, FirstAttempt));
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
            lock (_pendingLock)
            {
                _pendingCheckpointsByMatchId[matchId] = savedState;
            }

            _pendingWrites.Writer.TryWrite(new PendingRecordWrite(null, matchId, FirstAttempt));
        }

        internal async Task FinishWritingAsync()
        {
            _pendingWrites.Writer.TryComplete();
            _writingStopped.TrySetResult();
            await _writerTask;
            Task[] finishRetries;
            lock (_pendingLock)
            {
                finishRetries = _finishRetries.ToArray();
            }

            await Task.WhenAll(finishRetries);
        }

        private static bool IsTransient(Exception failure)
        {
            bool isTransient = (failure is NpgsqlException { IsTransient: true }) || (failure.InnerException is NpgsqlException { IsTransient: true });

            return isTransient;
        }

        private static bool IsFinishedTask(Task finishRetry)
        {
            bool isFinished = finishRetry.IsCompleted;

            return isFinished;
        }

        private static void LogWriteFailure(string failureMessage, int matchId, Exception exception)
        {
            _log.Error(string.Format(CultureInfo.InvariantCulture, failureMessage, matchId), exception);
        }

        private static void ReportFinishWritten(MatchFinish matchFinish, bool isFinished)
        {
            if (isFinished)
            {
                _log.InfoFormat(CultureInfo.InvariantCulture, FinishWrittenMessage, matchFinish.MatchId, matchFinish.EndReason);
            }
            else
            {
                _log.WarnFormat(CultureInfo.InvariantCulture, FinishMissingMessage, matchFinish.MatchId);
            }
        }

        private async Task WritePendingAsync()
        {
            await foreach (PendingRecordWrite pendingWrite in _pendingWrites.Reader.ReadAllAsync())
            {
                if (pendingWrite.MatchFinish is MatchFinish matchFinish)
                {
                    await WriteFinishAsync(matchFinish, pendingWrite.AttemptNumber);
                }
                else if (pendingWrite.CheckpointMatchId is int checkpointMatchId)
                {
                    await WriteCheckpointAsync(checkpointMatchId);
                }
            }
        }

        private async Task WriteFinishAsync(MatchFinish matchFinish, int attemptNumber)
        {
            bool isLastAttempt = _writingStopped.Task.IsCompleted;
            Exception? failure = await AttemptToWriteFinishAsync(matchFinish);
            if (failure is null)
            {
                _failingCheckpointMatchIds.Remove(matchFinish.MatchId);
            }
            else if (isLastAttempt)
            {
                LogWriteFailure(FinishNotWrittenMessage, matchFinish.MatchId, failure);
            }
            else if (!IsTransient(failure))
            {
                LogWriteFailure(FinishRejectedMessage, matchFinish.MatchId, failure);
            }
            else if (attemptNumber >= MostFinishAttempts)
            {
                _log.Error(string.Format(CultureInfo.InvariantCulture, FinishAbandonedMessage, matchFinish.MatchId, MostFinishAttempts), failure);
            }
            else
            {
                RetryFinish(matchFinish, attemptNumber, failure);
            }
        }

        private void RetryFinish(MatchFinish matchFinish, int attemptNumber, Exception failure)
        {
            if (attemptNumber == FirstAttempt)
            {
                _log.Warn(string.Format(CultureInfo.InvariantCulture, FinishRetriedMessage, matchFinish.MatchId, FinishRetrySeconds, MostFinishAttempts), failure);
            }

            Task finishRetry = RetryFinishLaterAsync(matchFinish, attemptNumber + 1);
            lock (_pendingLock)
            {
                _finishRetries.RemoveAll(IsFinishedTask);
                _finishRetries.Add(finishRetry);
            }
        }

        private async Task RetryFinishLaterAsync(MatchFinish matchFinish, int nextAttemptNumber)
        {
            await Task.WhenAny(Task.Delay(_finishRetryDelay, _timeProvider), _writingStopped.Task);
            bool isQueued = _pendingWrites.Writer.TryWrite(new PendingRecordWrite(matchFinish, null, nextAttemptNumber));
            if (!isQueued)
            {
                await WriteLastFinishAttemptAsync(matchFinish);
            }
        }

        private async Task WriteLastFinishAttemptAsync(MatchFinish matchFinish)
        {
            Exception? failure = await AttemptToWriteFinishAsync(matchFinish);
            if (failure is not null)
            {
                LogWriteFailure(FinishNotWrittenMessage, matchFinish.MatchId, failure);
            }
        }

        private async Task<Exception?> AttemptToWriteFinishAsync(MatchFinish matchFinish)
        {
            Exception? failure = null;
            try
            {
                bool isFinished = await _matchRecordRepository.FinishWithResultsAsync(matchFinish);
                ReportFinishWritten(matchFinish, isFinished);
            }
            catch (NpgsqlException exception)
            {
                failure = exception;
            }
            catch (DbUpdateException exception)
            {
                failure = exception;
            }

            return failure;
        }

        private async Task WriteCheckpointAsync(int matchId)
        {
            MatchState? savedState = TakePendingCheckpoint(matchId);
            if (savedState is not null)
            {
                await SaveCheckpointAsync(matchId, savedState);
            }
        }

        private MatchState? TakePendingCheckpoint(int matchId)
        {
            MatchState? pendingState;
            lock (_pendingLock)
            {
                _pendingCheckpointsByMatchId.Remove(matchId, out pendingState);
            }

            return pendingState;
        }

        private async Task SaveCheckpointAsync(int matchId, MatchState savedState)
        {
            try
            {
                bool isSaved = await _matchStateRepository.SaveAsync(savedState);
                ReportCheckpointWritten(matchId, isSaved);
            }
            catch (NpgsqlException exception)
            {
                ReportCheckpointFailure(matchId, CheckpointFailedMessage, exception);
            }
            catch (DbUpdateException exception)
            {
                ReportCheckpointFailure(matchId, CheckpointFailedMessage, exception);
            }
        }

        private void ReportCheckpointWritten(int matchId, bool isSaved)
        {
            if (!isSaved)
            {
                ReportCheckpointFailure(matchId, CheckpointMatchMissingMessage, null);
            }
            else if (_failingCheckpointMatchIds.Remove(matchId))
            {
                _log.InfoFormat(CultureInfo.InvariantCulture, CheckpointResumedMessage, matchId);
            }
        }

        private void ReportCheckpointFailure(int matchId, string failureMessage, Exception? failure)
        {
            if (!_failingCheckpointMatchIds.Add(matchId))
            {
                return;
            }

            string checkpointMessage = string.Format(CultureInfo.InvariantCulture, failureMessage, matchId);
            if (failure is null)
            {
                _log.Warn(checkpointMessage);
            }
            else if (IsTransient(failure))
            {
                _log.Warn(checkpointMessage, failure);
            }
            else
            {
                _log.Error(checkpointMessage, failure);
            }
        }
    }
}

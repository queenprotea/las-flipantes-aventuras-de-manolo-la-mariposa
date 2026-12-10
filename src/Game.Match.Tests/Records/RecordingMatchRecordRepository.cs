using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Game.Persistence;

namespace Game.Match.Tests
{
    internal sealed class RecordingMatchRecordRepository : IMatchRecordRepository
    {
        private const int NoFinishedMatches = 0;

        private readonly Lock _recordLock = new Lock();
        private readonly TaskCompletionSource<RecordedFinish> _firstFinish = new TaskCompletionSource<RecordedFinish>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<IReadOnlyList<MatchParticipant>> _firstResults = new TaskCompletionSource<IReadOnlyList<MatchParticipant>>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly List<int> _finishedMatchIds = new List<int>();
        private readonly Queue<Exception> _finishFailures = new Queue<Exception>();
        private readonly TaskCompletionSource _firstFinishAttempt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        private int _lastMatchId;
        private int _lastRoomId;
        private int _lastPlayerCount;
        private IReadOnlyList<MatchParticipant> _lastSeatedPlayers = Array.Empty<MatchParticipant>();
        private int _finishAttemptCount;
        private bool _isMatchInProgress = true;
        private TaskCompletionSource _finishGate = CreateOpenGate();

        internal int LastMatchId
        {
            get
            {
                lock (_recordLock)
                {
                    return _lastMatchId;
                }
            }
        }

        internal int LastRoomId
        {
            get
            {
                lock (_recordLock)
                {
                    return _lastRoomId;
                }
            }
        }

        internal int LastPlayerCount
        {
            get
            {
                lock (_recordLock)
                {
                    return _lastPlayerCount;
                }
            }
        }

        internal IReadOnlyList<MatchParticipant> LastSeatedPlayers
        {
            get
            {
                lock (_recordLock)
                {
                    return _lastSeatedPlayers;
                }
            }
        }

        internal IReadOnlyList<int> FinishedMatchIds
        {
            get
            {
                List<int> finishedMatchIds;
                lock (_recordLock)
                {
                    finishedMatchIds = new List<int>(_finishedMatchIds);
                }

                return finishedMatchIds;
            }
        }

        internal int FinishAttemptCount
        {
            get
            {
                lock (_recordLock)
                {
                    return _finishAttemptCount;
                }
            }
        }

        internal Task<RecordedFinish> FirstFinish => _firstFinish.Task;

        internal Task FirstFinishAttempt => _firstFinishAttempt.Task;

        internal Task<IReadOnlyList<MatchParticipant>> FirstResults => _firstResults.Task;

        internal List<int> InProgressMatchIds { get; } = new List<int>();

        public Task<int> CountFinishedByPlayerAsync(int playerId)
        {
            Task<int> counting = Task.FromResult(NoFinishedMatches);

            return counting;
        }

        public Task<List<MatchRecord>> ListFinishedPageByPlayerAsync(int playerId, int skippedCount, int pageSize)
        {
            Task<List<MatchRecord>> listing = Task.FromResult(new List<MatchRecord>());

            return listing;
        }

        public Task<MatchRecord?> FindFinishedAsync(int matchId)
        {
            Task<MatchRecord?> finding = Task.FromResult<MatchRecord?>(null);

            return finding;
        }

        public Task<int> CreateWithParticipantsAsync(int roomId, int playerCount, IReadOnlyList<MatchParticipant> seatedPlayers)
        {
            int createdMatchId;
            lock (_recordLock)
            {
                _lastMatchId++;
                _lastRoomId = roomId;
                _lastPlayerCount = playerCount;
                _lastSeatedPlayers = seatedPlayers;
                createdMatchId = _lastMatchId;
            }

            Task<int> creation = Task.FromResult(createdMatchId);

            return creation;
        }

        public Task<List<int>> ListInProgressIdsAsync()
        {
            Task<List<int>> listing = Task.FromResult(new List<int>(InProgressMatchIds));

            return listing;
        }

        public async Task<bool> FinishWithResultsAsync(MatchFinish matchFinish)
        {
            Exception? failure;
            Task finishGate;
            lock (_recordLock)
            {
                _finishAttemptCount++;
                _finishFailures.TryDequeue(out failure);
                finishGate = _finishGate.Task;
            }

            _firstFinishAttempt.TrySetResult();
            await finishGate;
            if (failure is not null)
            {
                throw failure;
            }

            bool isFinished = RecordFinished(matchFinish);

            return isFinished;
        }

        internal void FailNextFinish(Exception failure)
        {
            lock (_recordLock)
            {
                _finishFailures.Enqueue(failure);
            }
        }

        internal void HoldFinishes()
        {
            lock (_recordLock)
            {
                _finishGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }

        internal void ReleaseFinishes()
        {
            lock (_recordLock)
            {
                _finishGate.TrySetResult();
            }
        }

        internal void LoseTheMatches()
        {
            lock (_recordLock)
            {
                _isMatchInProgress = false;
            }
        }

        private static TaskCompletionSource CreateOpenGate()
        {
            var openGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            openGate.SetResult();

            return openGate;
        }

        private bool RecordFinished(MatchFinish matchFinish)
        {
            bool isFinished;
            lock (_recordLock)
            {
                isFinished = _isMatchInProgress;
                if (isFinished)
                {
                    _finishedMatchIds.Add(matchFinish.MatchId);
                }
            }

            _firstResults.TrySetResult(matchFinish.PlayerResults);
            _firstFinish.TrySetResult(new RecordedFinish(matchFinish.MatchId, matchFinish.EndReason));

            return isFinished;
        }

        public Task<bool> HasInProgressByPlayerAsync(int playerId)
        {
            Task<bool> checking = Task.FromResult(false);

            return checking;
        }

        public Task<List<int>> ListIdsByPlayerAsync(int playerId)
        {
            Task<List<int>> listing = Task.FromResult(new List<int>());

            return listing;
        }

        public Task<int> DeleteFinishedWithoutParticipantsAsync(IReadOnlyCollection<int> matchIds)
        {
            Task<int> deletion = Task.FromResult(NoFinishedMatches);

            return deletion;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Game.Persistence;

namespace Game.Match.Tests
{
    internal sealed class RecordingMatchStateRepository : IMatchStateRepository
    {
        private readonly Lock _stateLock = new Lock();
        private readonly List<MatchState> _savedStates = new List<MatchState>();
        private readonly TaskCompletionSource _firstSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _firstSaveAttempt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        private bool _isMatchStored = true;

        internal List<MatchState> StoredStates { get; } = new List<MatchState>();

        internal Task FirstSave => _firstSave.Task;

        internal Task FirstSaveAttempt => _firstSaveAttempt.Task;

        internal IReadOnlyList<MatchState> SavedStates
        {
            get
            {
                List<MatchState> savedStates;
                lock (_stateLock)
                {
                    savedStates = _savedStates.ToList();
                }

                return savedStates;
            }
        }

        public Task<bool> SaveAsync(MatchState savedState)
        {
            bool isSaved;
            lock (_stateLock)
            {
                isSaved = _isMatchStored;
                if (isSaved)
                {
                    _savedStates.Add(savedState);
                }
            }

            if (isSaved)
            {
                _firstSave.TrySetResult();
            }

            _firstSaveAttempt.TrySetResult();
            Task<bool> saving = Task.FromResult(isSaved);

            return saving;
        }

        internal void ChangeMatchStored(bool isMatchStored)
        {
            lock (_stateLock)
            {
                _isMatchStored = isMatchStored;
            }
        }

        public Task<List<MatchState>> ListAsync()
        {
            Task<List<MatchState>> listing = Task.FromResult(StoredStates.ToList());

            return listing;
        }
    }
}

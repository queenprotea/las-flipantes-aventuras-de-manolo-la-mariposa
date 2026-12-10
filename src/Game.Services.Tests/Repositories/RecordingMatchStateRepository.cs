using System.Collections.Generic;
using System.Threading.Tasks;

using Game.Persistence;

namespace Game.Services.Tests
{
    internal sealed class RecordingMatchStateRepository : IMatchStateRepository
    {
        public Task<bool> SaveAsync(MatchState savedState)
        {
            Task<bool> saving = Task.FromResult(true);

            return saving;
        }

        public Task<List<MatchState>> ListAsync()
        {
            Task<List<MatchState>> listing = Task.FromResult(new List<MatchState>());

            return listing;
        }
    }
}

using System.Collections.Generic;
using System.Threading.Tasks;

using Game.Persistence;

namespace Game.Match.Tests
{
    internal sealed class RecordingMatchParticipantRepository : IMatchParticipantRepository
    {
        public Task<List<MatchParticipant>> ListByMatchesAsync(IReadOnlyCollection<int> matchIds)
        {
            Task<List<MatchParticipant>> listing = Task.FromResult(new List<MatchParticipant>());

            return listing;
        }
    }
}

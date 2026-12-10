using System.Collections.Generic;
using System.Threading.Tasks;

namespace Game.Persistence
{
    public interface IMatchParticipantRepository
    {
        Task<List<MatchParticipant>> ListByMatchesAsync(IReadOnlyCollection<int> matchIds);
    }
}

using System.Collections.Generic;
using System.Threading.Tasks;

namespace Game.Persistence
{
    public interface IMatchStateRepository
    {
        Task<bool> SaveAsync(MatchState savedState);

        Task<List<MatchState>> ListAsync();
    }
}

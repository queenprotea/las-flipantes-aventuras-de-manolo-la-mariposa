using System;
using System.Threading.Tasks;

namespace Game.Persistence
{
    public interface IRoomRecordRepository
    {
        Task<int?> CreateAsync(string code, string visibility);

        Task<bool> CloseAsync(int roomId, DateTime closedAt);

        Task<int> CloseAllOpenAsync(DateTime closedAt);
    }
}

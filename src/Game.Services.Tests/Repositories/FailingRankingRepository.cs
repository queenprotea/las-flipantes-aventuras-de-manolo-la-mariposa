using System.Collections.Generic;
using System.Threading.Tasks;

using Game.Persistence;

using Npgsql;

namespace Game.Services.Tests
{
    internal sealed class FailingRankingRepository : IRankingRepository
    {
        private readonly NpgsqlException _failure;

        public FailingRankingRepository(NpgsqlException failure)
        {
            _failure = failure;
        }

        public Task<List<PlayerRanking>> GetGlobalRankingAsync()
        {
            throw _failure;
        }
    }
}

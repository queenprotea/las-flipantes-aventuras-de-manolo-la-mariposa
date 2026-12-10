using System.Collections.Generic;
using System.Threading.Tasks;

using Game.Persistence;

using Npgsql;

namespace Game.Services.Tests
{
    internal sealed class FailingPlayerRepository : IPlayerRepository
    {
        private const string FailureMessage = "The test database is down.";

        private readonly NpgsqlException _failure;

        public FailingPlayerRepository()
            : this(new NpgsqlException(FailureMessage))
        {
        }

        public FailingPlayerRepository(NpgsqlException failure)
        {
            _failure = failure;
        }

        public Task<long> CountAsync()
        {
            throw _failure;
        }

        public Task<PlayerCreation> CreateAsync(string username, string email, string passwordHash)
        {
            throw _failure;
        }

        public Task<Player?> FindByUsernameAsync(string username)
        {
            throw _failure;
        }

        public Task<Player?> FindByEmailAsync(string email)
        {
            throw _failure;
        }

        public Task<Player?> FindByIdAsync(int playerId)
        {
            throw _failure;
        }

        public Task<string?> FindAvatarReferenceAsync(int playerId)
        {
            throw _failure;
        }

        public Task<ProfileUpdateOutcome> UpdateProfileAsync(int playerId, string username, string? avatarReference)
        {
            throw _failure;
        }

        public Player? FindByUsername(string username)
        {
            throw _failure;
        }

        public List<Player> ListByIds(IReadOnlyCollection<int> playerIds)
        {
            throw _failure;
        }

        public Task<List<Player>> ListByIdsAsync(IReadOnlyCollection<int> playerIds)
        {
            throw _failure;
        }

        public Task<bool> DeleteAsync(int playerId)
        {
            throw _failure;
        }
    }
}

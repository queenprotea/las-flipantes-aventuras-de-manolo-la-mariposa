using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

namespace Game.Persistence
{
    public sealed class MatchStateRepository : IMatchStateRepository
    {
        internal const string MatchForeignKey = "fk_match_state_match";

        private readonly IDbContextFactory<TorresDbContext> _contextFactory;

        public MatchStateRepository(IDbContextFactory<TorresDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public Task<bool> SaveAsync(MatchState savedState)
        {
            ArgumentNullException.ThrowIfNull(savedState);

            Task<bool> saving = WriteStateAsync(savedState);

            return saving;
        }

        public Task<List<MatchState>> ListAsync()
        {
            Task<List<MatchState>> listing = ReadStatesAsync();

            return listing;
        }

        internal static bool IsMissingMatchViolation(DbUpdateException exception)
        {
            bool isMissingMatchViolation = DatabaseViolation.FindViolatedConstraint(exception) == MatchForeignKey;

            return isMissingMatchViolation;
        }

        private async Task<bool> WriteStateAsync(MatchState savedState)
        {
            await using TorresDbContext databaseContext = await _contextFactory.CreateDbContextAsync();

            int updatedCount = await databaseContext.MatchStates
                .Where(storedState => storedState.MatchId == savedState.MatchId)
                .ExecuteUpdateAsync(stateUpdate => stateUpdate
                    .SetProperty(storedState => storedState.RoundNumber, savedState.RoundNumber)
                    .SetProperty(storedState => storedState.TurnNumber, savedState.TurnNumber)
                    .SetProperty(storedState => storedState.ActiveSeatNumber, savedState.ActiveSeatNumber)
                    .SetProperty(storedState => storedState.StateDocument, savedState.StateDocument)
                    .SetProperty(storedState => storedState.SavedAt, savedState.SavedAt));
            bool isSaved = true;
            if (updatedCount == 0)
            {
                databaseContext.MatchStates.Add(savedState);
                isSaved = await InsertStateAsync(databaseContext);
            }

            return isSaved;
        }

        private static async Task<bool> InsertStateAsync(TorresDbContext databaseContext)
        {
            bool isInserted = true;
            try
            {
                await databaseContext.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (IsMissingMatchViolation(exception))
            {
                isInserted = false;
            }

            return isInserted;
        }

        private async Task<List<MatchState>> ReadStatesAsync()
        {
            await using TorresDbContext databaseContext = await _contextFactory.CreateDbContextAsync();

            List<MatchState> savedStates = await databaseContext.MatchStates
                .AsNoTracking()
                .ToListAsync();

            return savedStates;
        }
    }
}

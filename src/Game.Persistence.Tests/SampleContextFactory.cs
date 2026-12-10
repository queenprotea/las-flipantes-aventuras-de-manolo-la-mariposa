using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Game.Persistence.Tests
{
    internal sealed class SampleContextFactory : IDbContextFactory<TorresDbContext>
    {
        private readonly DbContextOptions<TorresDbContext> _contextOptions = new DbContextOptionsBuilder<TorresDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(IgnoreTransactions)
            .Options;

        public TorresDbContext CreateDbContext()
        {
            var databaseContext = new TorresDbContext(_contextOptions);

            return databaseContext;
        }

        private static void IgnoreTransactions(WarningsConfigurationBuilder warnings)
        {
            warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning);
        }

        internal async Task AddAsync<TRecord>(params TRecord[] newRecords)
            where TRecord : class
        {
            await using TorresDbContext databaseContext = CreateDbContext();
            databaseContext.AddRange(newRecords);
            await databaseContext.SaveChangesAsync();
        }

        internal async Task<List<TRecord>> ListAsync<TRecord>()
            where TRecord : class
        {
            await using TorresDbContext databaseContext = CreateDbContext();
            List<TRecord> storedRecords = await databaseContext.Set<TRecord>().AsNoTracking().ToListAsync();

            return storedRecords;
        }
    }
}

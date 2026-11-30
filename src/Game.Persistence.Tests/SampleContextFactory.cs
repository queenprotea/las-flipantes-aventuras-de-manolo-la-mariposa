using Microsoft.EntityFrameworkCore;

namespace Game.Persistence.Tests
{
    internal sealed class SampleContextFactory : IDbContextFactory<TorresDbContext>
    {
        public TorresDbContext CreateDbContext()
        {
            var databaseContext = new TorresDbContext(SampleDatabase.ReadContextOptions());

            return databaseContext;
        }
    }
}

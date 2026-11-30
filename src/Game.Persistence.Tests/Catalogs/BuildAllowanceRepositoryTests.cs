using System.Collections.Generic;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class BuildAllowanceRepositoryTests : IAsyncLifetime
    {
        private const int SeededAllowances = 32;

        private readonly BuildAllowanceRepository _allowanceRepository = new BuildAllowanceRepository(SampleDatabase.ContextFactory);

        public Task InitializeAsync()
        {
            Task reset = SampleDatabase.ResetAsync();

            return reset;
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_GetAllAsync_AfterTheSeed_ListsEveryAllowance()
        {
            List<BuildAllowance> buildAllowances = await _allowanceRepository.GetAllAsync();

            Assert.Equal(SeededAllowances, buildAllowances.Count);
        }
    }
}

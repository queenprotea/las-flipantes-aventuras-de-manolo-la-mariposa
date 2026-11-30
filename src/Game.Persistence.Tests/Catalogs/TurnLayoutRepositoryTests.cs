using System.Collections.Generic;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class TurnLayoutRepositoryTests : IAsyncLifetime
    {
        private const int SeededLayouts = 9;

        private readonly TurnLayoutRepository _layoutRepository = new TurnLayoutRepository(SampleDatabase.ContextFactory);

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
        public async Task Test_GetAllAsync_AfterTheSeed_ListsEveryLayout()
        {
            List<TurnLayout> turnLayouts = await _layoutRepository.GetAllAsync();

            Assert.Equal(SeededLayouts, turnLayouts.Count);
        }
    }
}

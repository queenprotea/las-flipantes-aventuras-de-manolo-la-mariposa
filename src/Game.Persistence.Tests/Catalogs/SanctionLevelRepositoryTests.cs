using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class SanctionLevelRepositoryTests : IAsyncLifetime
    {
        private const short FirstLevel = 1;
        private const short SecondLevel = 2;
        private const short ThirdLevel = 3;

        private static readonly TimeSpan _firstLevelDuration = TimeSpan.FromHours(5);

        private readonly SanctionLevelRepository _levelRepository = new SanctionLevelRepository(SampleDatabase.ContextFactory);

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
        public async Task Test_ListAsync_AfterTheSeed_SortsByLevel()
        {
            List<SanctionLevel> sanctionLevels = await _levelRepository.ListAsync();

            Assert.Equal(new short[] { FirstLevel, SecondLevel, ThirdLevel }, sanctionLevels.Select(sanctionLevel => sanctionLevel.Level));
        }

        [Fact]
        public async Task Test_ListAsync_AfterTheSeed_ReadsTheFirstDuration()
        {
            List<SanctionLevel> sanctionLevels = await _levelRepository.ListAsync();

            TimeSpan firstDuration = sanctionLevels.First().BanDuration;
            Assert.Equal(_firstLevelDuration, firstDuration);
        }
    }
}

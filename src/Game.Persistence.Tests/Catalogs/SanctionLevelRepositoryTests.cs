using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class SanctionLevelRepositoryTests
    {
        private const short FirstLevel = 1;
        private const short SecondLevel = 2;
        private const short ThirdLevel = 3;

        private static readonly short[] _levelsInOrder = new short[] { FirstLevel, SecondLevel, ThirdLevel };
        private static readonly TimeSpan _banDuration = TimeSpan.FromHours(5);

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly SanctionLevelRepository _levelRepository;

        public SanctionLevelRepositoryTests()
        {
            _levelRepository = new SanctionLevelRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_ListAsync_WithStoredLevels_SortsByLevel()
        {
            await _contextFactory.AddAsync(CreateLevel(ThirdLevel), CreateLevel(FirstLevel), CreateLevel(SecondLevel));

            List<SanctionLevel> sanctionLevels = await _levelRepository.ListAsync();

            Assert.Equal(_levelsInOrder, sanctionLevels.Select(sanctionLevel => sanctionLevel.Level));
        }

        private static SanctionLevel CreateLevel(short level)
        {
            var sanctionLevel = new SanctionLevel { Level = level, BanDuration = _banDuration };

            return sanctionLevel;
        }
    }
}

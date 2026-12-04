using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class TurnLayoutRepositoryTests
    {
        private const short ThreePlayers = 3;
        private const short FirstRound = 1;
        private const short SecondRound = 2;
        private const short TurnCount = 8;

        private static readonly short[] _roundsInOrder = new short[] { FirstRound, SecondRound, FirstRound };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly TurnLayoutRepository _layoutRepository;

        public TurnLayoutRepositoryTests()
        {
            _layoutRepository = new TurnLayoutRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_GetAllAsync_WithStoredLayouts_SortsByPlayersAndRound()
        {
            await _contextFactory.AddAsync(
                CreateLayout(ThreePlayers, FirstRound),
                CreateLayout(SampleRecords.TwoPlayers, SecondRound),
                CreateLayout(SampleRecords.TwoPlayers, FirstRound));

            List<TurnLayout> turnLayouts = await _layoutRepository.GetAllAsync();

            Assert.Equal(_roundsInOrder, turnLayouts.Select(turnLayout => turnLayout.RoundNumber));
        }

        private static TurnLayout CreateLayout(short playerCount, short roundNumber)
        {
            var turnLayout = new TurnLayout { PlayerCount = playerCount, RoundNumber = roundNumber, TurnCount = TurnCount };

            return turnLayout;
        }
    }
}

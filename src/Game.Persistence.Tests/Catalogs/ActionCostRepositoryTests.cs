using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class ActionCostRepositoryTests
    {
        private const string PlacementCode = "caterpillar_placement";
        private const string GrowthCode = "flower_growth";
        private const short PlacementCost = 2;
        private const short GrowthCost = 1;

        private static readonly string[] _codesInOrder = new string[] { PlacementCode, GrowthCode };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly ActionCostRepository _costRepository;

        public ActionCostRepositoryTests()
        {
            _costRepository = new ActionCostRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_GetAllAsync_WithStoredCosts_SortsByCode()
        {
            await _contextFactory.AddAsync(
                new ActionCost { ActionCode = GrowthCode, ActionPointCost = GrowthCost },
                new ActionCost { ActionCode = PlacementCode, ActionPointCost = PlacementCost });

            List<ActionCost> actionCosts = await _costRepository.GetAllAsync();

            Assert.Equal(_codesInOrder, actionCosts.Select(actionCost => actionCost.ActionCode));
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class ActionCostRepositoryTests : IAsyncLifetime
    {
        private const int SeededCosts = 6;
        private const short PlacementCost = 2;

        private readonly ActionCostRepository _costRepository = new ActionCostRepository(SampleDatabase.ContextFactory);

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
        public async Task Test_GetAllAsync_AfterTheSeed_ListsEveryCost()
        {
            List<ActionCost> actionCosts = await _costRepository.GetAllAsync();

            Assert.Equal(SeededCosts, actionCosts.Count);
        }

        [Fact]
        public async Task Test_GetAllAsync_AfterTheSeed_ChargesTwoForAPlacement()
        {
            List<ActionCost> actionCosts = await _costRepository.GetAllAsync();

            ActionCost placementCost = actionCosts.Single(actionCost => actionCost.ActionCode == ActionCostCodes.CaterpillarPlacement);
            Assert.Equal(PlacementCost, placementCost.ActionPointCost);
        }
    }
}

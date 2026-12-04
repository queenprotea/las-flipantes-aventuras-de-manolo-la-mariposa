using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class BuildAllowanceRepositoryTests
    {
        private const short FirstRound = 1;
        private const short FirstTurn = 1;
        private const short SecondTurn = 2;
        private const short ThirdTurn = 3;
        private const short BuildingCount = 1;

        private static readonly short[] _turnsInOrder = new short[] { FirstTurn, SecondTurn, ThirdTurn };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly BuildAllowanceRepository _allowanceRepository;

        public BuildAllowanceRepositoryTests()
        {
            _allowanceRepository = new BuildAllowanceRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_GetAllAsync_WithStoredAllowances_SortsByTurn()
        {
            await _contextFactory.AddAsync(CreateAllowance(ThirdTurn), CreateAllowance(FirstTurn), CreateAllowance(SecondTurn));

            List<BuildAllowance> buildAllowances = await _allowanceRepository.GetAllAsync();

            Assert.Equal(_turnsInOrder, buildAllowances.Select(buildAllowance => buildAllowance.TurnNumber));
        }

        private static BuildAllowance CreateAllowance(short turnNumber)
        {
            var buildAllowance = new BuildAllowance
            {
                PlayerCount = SampleRecords.TwoPlayers,
                RoundNumber = FirstRound,
                TurnNumber = turnNumber,
                BuildingCount = BuildingCount,
            };

            return buildAllowance;
        }
    }
}

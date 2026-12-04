using System.Collections.Generic;
using System.Linq;

using Game.Contracts;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class MatchBoardSettingsTests
    {
        private const string FirstRowKey = "MatchBoard:StartingFlowers:0:Row";
        private const string FirstColumnKey = "MatchBoard:StartingFlowers:0:Column";
        private const string SecondRowKey = "MatchBoard:StartingFlowers:1:Row";
        private const string SecondColumnKey = "MatchBoard:StartingFlowers:1:Column";
        private const string FirstRowText = "1";
        private const string FirstColumnText = "1";
        private const string SecondRowText = "6";
        private const string SecondColumnText = "6";
        private const int TwoFlowers = 2;
        private const int FlowerRow = 3;
        private const int FlowerColumn = 4;

        [Fact]
        public void Test_ReadFromConfiguration_WithoutSection_ReadsNoFlowers()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            MatchBoardSettings settings = MatchBoardSettings.ReadFromConfiguration(configuration);

            Assert.Empty(settings.StartingFlowers);
        }

        [Fact]
        public void Test_ReadFromConfiguration_WithTwoFlowers_ReadsTwo()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(new Dictionary<string, string?> { { FirstRowKey, FirstRowText }, { FirstColumnKey, FirstColumnText }, { SecondRowKey, SecondRowText }, { SecondColumnKey, SecondColumnText } });

            MatchBoardSettings settings = MatchBoardSettings.ReadFromConfiguration(configuration);

            Assert.Equal(TwoFlowers, settings.StartingFlowers.Count);
        }

        [Fact]
        public void Test_BuildStartingCells_WithAFlower_KeepsItsRow()
        {
            MatchBoardSettings settings = CreateSettingsWithOneFlower();

            List<MatchCell> startingCells = settings.BuildStartingCells();

            MatchCell startingCell = startingCells.Single();
            Assert.Equal(FlowerRow, startingCell.Row);
        }

        [Fact]
        public void Test_BuildStartingCells_WithAFlower_KeepsItsColumn()
        {
            MatchBoardSettings settings = CreateSettingsWithOneFlower();

            List<MatchCell> startingCells = settings.BuildStartingCells();

            MatchCell startingCell = startingCells.Single();
            Assert.Equal(FlowerColumn, startingCell.Column);
        }

        private static MatchBoardSettings CreateSettingsWithOneFlower()
        {
            var settings = new MatchBoardSettings
            {
                StartingFlowers = new List<StartingFlowerSetting> { new StartingFlowerSetting { Row = FlowerRow, Column = FlowerColumn } },
            };

            return settings;
        }
    }
}

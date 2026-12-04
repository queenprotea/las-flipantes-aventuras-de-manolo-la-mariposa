using System.Collections.Generic;

using Game.Contracts;

using Torres.Client.Scene;

using Xunit;

namespace Torres.Client.Tests
{
    public sealed class MatchCellConversionTests
    {
        private const int CellRow = 3;
        private const int CellColumn = 4;

        private static readonly BoardCell _boardCell = new BoardCell(CellRow, CellColumn);

        private readonly MatchCell _matchCell = new MatchCell
        {
            Row = CellRow,
            Column = CellColumn,
        };

        [Fact]
        public void Test_CreateBoardCell_OfAMatchCell_KeepsItsPosition()
        {
            BoardCell boardCell = MatchCellConversion.CreateBoardCell(_matchCell);

            Assert.Equal(_boardCell, boardCell);
        }

        [Fact]
        public void Test_CreateBoardCells_OfOneMatchCell_ReturnsItsBoardCell()
        {
            IReadOnlyList<BoardCell> boardCells = MatchCellConversion.CreateBoardCells(new List<MatchCell> { _matchCell });

            Assert.Equal(new BoardCell[] { _boardCell }, boardCells);
        }

        [Fact]
        public void Test_BuildMatchCell_OfABoardCell_KeepsTheRow()
        {
            MatchCell matchCell = MatchCellConversion.BuildMatchCell(_boardCell);

            Assert.Equal(CellRow, matchCell.Row);
        }

        [Fact]
        public void Test_BuildMatchCell_OfABoardCell_KeepsTheColumn()
        {
            MatchCell matchCell = MatchCellConversion.BuildMatchCell(_boardCell);

            Assert.Equal(CellColumn, matchCell.Column);
        }
    }
}

using System.Collections.Generic;
using System.Linq;

using Game.Contracts;

namespace Torres.Client.Scene
{
    internal static class MatchCellConversion
    {
        internal static BoardCell CreateBoardCell(MatchCell matchCell)
        {
            var boardCell = new BoardCell(matchCell.Row, matchCell.Column);

            return boardCell;
        }

        internal static IReadOnlyList<BoardCell> CreateBoardCells(IReadOnlyList<MatchCell> cells)
        {
            List<BoardCell> boardCells = cells.Select(CreateBoardCell).ToList();

            return boardCells;
        }

        internal static MatchCell BuildMatchCell(BoardCell boardCell)
        {
            var matchCell = new MatchCell
            {
                Row = boardCell.Row,
                Column = boardCell.Column,
            };

            return matchCell;
        }
    }
}

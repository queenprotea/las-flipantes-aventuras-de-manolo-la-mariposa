using Game.Contracts;
using Game.Domain;

namespace Game.Match
{
    internal static class MatchCellConversion
    {
        internal static BoardCell CreateBoardCell(MatchCell matchCell)
        {
            var boardCell = new BoardCell(matchCell.Row, matchCell.Column);

            return boardCell;
        }

        internal static CaterpillarMove CreateCaterpillarMove(MatchMove matchMove)
        {
            var caterpillarMove = new CaterpillarMove(CreateBoardCell(matchMove.Origin), CreateBoardCell(matchMove.Destination));

            return caterpillarMove;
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

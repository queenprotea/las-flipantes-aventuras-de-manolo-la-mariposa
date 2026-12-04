using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

using Game.Domain;

namespace Game.Match
{
    internal static class MatchCheckpointConversion
    {
        private const string MissingPartMessage = "The saved match state is missing a part.";
        private const string SeatOrderMessage = "The saved match state must number its seats from 1 in order, each with a different player or guest.";
        private const string SeatReferenceMessage = "The saved match state names a seat that does not exist.";
        private const int NoEntrantId = 0;

        internal static MatchCheckpoint BuildCheckpoint(MatchSnapshot stepSnapshot, string roomCode, IReadOnlyList<CheckpointSeat> seats)
        {
            var checkpoint = new MatchCheckpoint
            {
                RoomCode = roomCode,
                Seats = seats.ToList(),
                Phase = stepSnapshot.Phase,
                RoundNumber = stepSnapshot.RoundNumber,
                TurnRoundNumber = stepSnapshot.TurnRoundNumber,
                ActiveSeatNumber = stepSnapshot.ActiveSeatNumber,
                ActionPointsLeft = stepSnapshot.ActionPointsLeft,
                BuildsLeft = stepSnapshot.BuildsLeft,
                Flowers = stepSnapshot.Flowers.Select(BuildCheckpointFlower).ToList(),
                Caterpillars = stepSnapshot.Caterpillars.Select(BuildCheckpointCaterpillar).ToList(),
                ButterflyCell = stepSnapshot.ButterflyCell is BoardCell butterflyCell ? BuildCheckpointCell(butterflyCell) : null,
                Standings = stepSnapshot.Standings.Select(BuildCheckpointStanding).ToList(),
                SeatCards = stepSnapshot.SeatCards.Select(BuildCheckpointSeatCards).ToList(),
                PendingButterflySeatNumbers = stepSnapshot.PendingButterflySeatNumbers.ToList(),
            };

            return checkpoint;
        }

        internal static CheckpointSeat BuildCheckpointSeat(SeatedEntrant seatedEntrant, bool isRetired)
        {
            var checkpointSeat = new CheckpointSeat
            {
                SeatNumber = seatedEntrant.SeatNumber,
                EntrantId = seatedEntrant.Entrant.EntrantId,
                MemberId = seatedEntrant.Entrant.MemberId,
                DisplayName = seatedEntrant.Entrant.DisplayName,
                IsGuest = seatedEntrant.Entrant.IsGuest,
                Color = seatedEntrant.Entrant.SeatColor,
                IsRetired = isRetired,
            };

            return checkpointSeat;
        }

        internal static MatchSnapshot ReadSnapshot(MatchCheckpoint checkpoint)
        {
            int seatCount = Require(checkpoint.Seats).Count;
            List<Caterpillar> caterpillars = Require(checkpoint.Caterpillars).Select(ReadCaterpillar).ToList();
            List<SeatStanding> standings = Require(checkpoint.Standings).Select(ReadStanding).ToList();
            List<SeatCards> seatCards = Require(checkpoint.SeatCards).Select(ReadSeatCards).ToList();
            List<int> pendingButterflySeatNumbers = Require(checkpoint.PendingButterflySeatNumbers);
            EnsureSeatReferences(caterpillars.Select(caterpillar => caterpillar.SeatNumber).Concat(pendingButterflySeatNumbers), seatCount);
            EnsureSeatOrder(standings.Select(standing => standing.SeatNumber).ToList());
            EnsureSeatOrder(seatCards.Select(cards => cards.SeatNumber).ToList());
            BoardCell? butterflyCell = checkpoint.ButterflyCell is null ? null : ReadBoardCell(checkpoint.ButterflyCell);
            List<Flower> flowers = Require(checkpoint.Flowers).Select(ReadFlower).ToList();
            FinishCause? noFinishCause = null;
            var snapshot = new MatchSnapshot(checkpoint.Phase, checkpoint.RoundNumber, checkpoint.TurnRoundNumber, seatCount, checkpoint.ActiveSeatNumber, checkpoint.ActionPointsLeft, checkpoint.BuildsLeft, flowers, caterpillars, butterflyCell, standings, seatCards, pendingButterflySeatNumbers, noFinishCause);

            return snapshot;
        }

        internal static List<SeatedEntrant> ReadSeatedEntrants(MatchCheckpoint checkpoint)
        {
            List<CheckpointSeat> seats = Require(checkpoint.Seats).Select(Require).ToList();
            EnsureSeatOrder(seats.Select(seat => seat.SeatNumber).ToList());
            bool hasDistinctEntrants = seats.Select(seat => seat.EntrantId).Distinct().Count() == seats.Count;
            bool hasValidEntrants = seats.All(seat => (seat.EntrantId != NoEntrantId) && (seat.IsGuest == (seat.EntrantId < NoEntrantId)));
            if (!hasDistinctEntrants || !hasValidEntrants)
            {
                throw new ArgumentException(SeatOrderMessage, nameof(checkpoint));
            }

            List<SeatedEntrant> seatedEntrants = seats.Select(ReadSeatedEntrant).ToList();

            return seatedEntrants;
        }

        internal static List<int> FindRetiredSeatNumbers(MatchCheckpoint checkpoint)
        {
            List<int> retiredSeatNumbers = Require(checkpoint.Seats).Select(Require).Where(seat => seat.IsRetired).Select(seat => seat.SeatNumber).ToList();

            return retiredSeatNumbers;
        }

        private static TCheckpointPart Require<TCheckpointPart>(TCheckpointPart? checkpointPart)
            where TCheckpointPart : class
        {
            TCheckpointPart requiredPart = checkpointPart ?? throw new SerializationException(MissingPartMessage);

            return requiredPart;
        }

        private static void EnsureSeatOrder(List<int> seatNumbers)
        {
            bool isNumberedInOrder = seatNumbers.Select((seatNumber, seatIndex) => seatNumber == MatchTable.FirstSeatNumber + seatIndex).All(isInPlace => isInPlace);
            if (!isNumberedInOrder)
            {
                throw new ArgumentException(SeatOrderMessage, nameof(seatNumbers));
            }
        }

        private static void EnsureSeatReferences(IEnumerable<int> seatNumbers, int seatCount)
        {
            bool isEverySeatKnown = seatNumbers.All(seatNumber => (seatNumber >= MatchTable.FirstSeatNumber) && (seatNumber < MatchTable.FirstSeatNumber + seatCount));
            if (!isEverySeatKnown)
            {
                throw new ArgumentException(SeatReferenceMessage, nameof(seatNumbers));
            }
        }

        private static SeatedEntrant ReadSeatedEntrant(CheckpointSeat seat)
        {
            const bool IsSeatedActive = true;
            var entrant = new MatchEntrant(seat.EntrantId, seat.MemberId, Require(seat.DisplayName), seat.IsGuest, IsSeatedActive, seat.Color);
            var seatedEntrant = new SeatedEntrant(seat.SeatNumber, entrant);

            return seatedEntrant;
        }

        private static CheckpointCell BuildCheckpointCell(BoardCell boardCell)
        {
            var checkpointCell = new CheckpointCell
            {
                Row = boardCell.Row,
                Column = boardCell.Column,
            };

            return checkpointCell;
        }

        private static BoardCell ReadBoardCell(CheckpointCell? checkpointCell)
        {
            CheckpointCell requiredCell = Require(checkpointCell);
            var boardCell = new BoardCell(requiredCell.Row, requiredCell.Column);

            return boardCell;
        }

        private static CheckpointFlower BuildCheckpointFlower(Flower flower)
        {
            var checkpointFlower = new CheckpointFlower
            {
                Cell = BuildCheckpointCell(flower.Cell),
                Level = flower.Level,
            };

            return checkpointFlower;
        }

        private static Flower ReadFlower(CheckpointFlower? checkpointFlower)
        {
            CheckpointFlower requiredFlower = Require(checkpointFlower);
            var flower = new Flower(ReadBoardCell(requiredFlower.Cell), requiredFlower.Level);

            return flower;
        }

        private static CheckpointCaterpillar BuildCheckpointCaterpillar(Caterpillar caterpillar)
        {
            var checkpointCaterpillar = new CheckpointCaterpillar
            {
                SeatNumber = caterpillar.SeatNumber,
                Cell = BuildCheckpointCell(caterpillar.Cell),
            };

            return checkpointCaterpillar;
        }

        private static Caterpillar ReadCaterpillar(CheckpointCaterpillar? checkpointCaterpillar)
        {
            CheckpointCaterpillar requiredCaterpillar = Require(checkpointCaterpillar);
            var caterpillar = new Caterpillar(requiredCaterpillar.SeatNumber, ReadBoardCell(requiredCaterpillar.Cell));

            return caterpillar;
        }

        private static CheckpointStanding BuildCheckpointStanding(SeatStanding standing)
        {
            var checkpointStanding = new CheckpointStanding
            {
                SeatNumber = standing.SeatNumber,
                RoundScores = standing.RoundScores.Select(BuildCheckpointRoundScore).ToList(),
                IsRetired = standing.IsRetired,
                CardPoints = standing.CardPoints,
            };

            return checkpointStanding;
        }

        private static SeatStanding ReadStanding(CheckpointStanding? checkpointStanding)
        {
            CheckpointStanding requiredStanding = Require(checkpointStanding);
            List<SeatRoundScore> roundScores = Require(requiredStanding.RoundScores).Select(ReadRoundScore).ToList();
            var standing = new SeatStanding(requiredStanding.SeatNumber, roundScores, requiredStanding.IsRetired, requiredStanding.CardPoints);

            return standing;
        }

        private static CheckpointRoundScore BuildCheckpointRoundScore(SeatRoundScore roundScore)
        {
            var checkpointRoundScore = new CheckpointRoundScore
            {
                PlanterPoints = roundScore.PlanterPoints,
                ButterflyPoints = roundScore.ButterflyPoints,
                ScoredPlanterCount = roundScore.ScoredPlanterCount,
            };

            return checkpointRoundScore;
        }

        private static SeatRoundScore ReadRoundScore(CheckpointRoundScore? checkpointRoundScore)
        {
            CheckpointRoundScore requiredRoundScore = Require(checkpointRoundScore);
            var roundScore = new SeatRoundScore(requiredRoundScore.PlanterPoints, requiredRoundScore.ButterflyPoints, requiredRoundScore.ScoredPlanterCount);

            return roundScore;
        }

        private static CheckpointSeatCards BuildCheckpointSeatCards(SeatCards seatCards)
        {
            var checkpointSeatCards = new CheckpointSeatCards
            {
                SeatNumber = seatCards.SeatNumber,
                Hand = seatCards.Hand.ToList(),
                Deck = seatCards.Deck.ToList(),
                HasUsedPointsCard = seatCards.HasUsedPointsCard,
            };

            return checkpointSeatCards;
        }

        private static SeatCards ReadSeatCards(CheckpointSeatCards? checkpointSeatCards)
        {
            CheckpointSeatCards requiredSeatCards = Require(checkpointSeatCards);
            var seatCards = new SeatCards(requiredSeatCards.SeatNumber, Require(requiredSeatCards.Hand), Require(requiredSeatCards.Deck), requiredSeatCards.HasUsedPointsCard);

            return seatCards;
        }
    }
}

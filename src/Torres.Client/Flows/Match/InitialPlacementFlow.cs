using System;
using System.Collections.Generic;

using Game.Contracts;

using Torres.Client.Connection;
using Torres.Client.Localization;
using Torres.Client.Session;
using Torres.Client.Threading;

namespace Torres.Client.Flows
{
    internal sealed class InitialPlacementFlow
    {
        private static readonly Dictionary<MatchActionResult, string> _rejectionKeysByResult = new Dictionary<MatchActionResult, string>
        {
            [MatchActionResult.CellOccupied] = TextKeys.InitialPlacement.FlowerOccupiedNotice,
            [MatchActionResult.NotAFlower] = TextKeys.InitialPlacement.NotAFlowerNotice,
            [MatchActionResult.OutsideBoard] = TextKeys.InitialPlacement.NotAFlowerNotice,
            [MatchActionResult.TimeExpired] = TextKeys.InitialPlacement.TimeExpiredNotice,
            [MatchActionResult.NotInMatch] = TextKeys.Common.ServerErrorTitle,
            [MatchActionResult.NotIdentified] = TextKeys.Common.ServerErrorTitle,
            [MatchActionResult.NotYourTurn] = TextKeys.InitialPlacement.NotYourPlacementNotice,
            [MatchActionResult.WrongPhase] = TextKeys.InitialPlacement.NotYourPlacementNotice,
        };

        private readonly IGameSessionConnection _gameSessionConnection;
        private readonly PlayerSession _playerSession;
        private readonly PendingRequest<MatchActionResult> _placementRequest = new PendingRequest<MatchActionResult>();

        internal InitialPlacementFlow(IGameSessionConnection gameSessionConnection, PlayerSession playerSession)
        {
            _gameSessionConnection = gameSessionConnection;
            _playerSession = playerSession;
        }

        internal TimeSpan PlacementTimeLeft => _playerSession.StepTimeLeft;

        internal MatchView? CurrentMatchView => _playerSession.CurrentMatchView;

        internal string RoomCode => _playerSession.CurrentRoom?.Code ?? string.Empty;

        internal static bool IsViewerPlacing(MatchView matchView)
        {
            bool isViewerPlacing = (matchView.Phase != MatchPhase.PlayerTurn) && (matchView.ActiveSeatNumber == matchView.ViewerSeatNumber);

            return isViewerPlacing;
        }

        internal static ScreenId? FindPhaseScreen(MatchView matchView)
        {
            ScreenId? phaseScreen = matchView.Phase switch
            {
                MatchPhase.PlayerTurn => ScreenId.Match,
                MatchPhase.Finished => ScreenId.Result,
                MatchPhase.CaterpillarPlacement or MatchPhase.ButterflyPlacement or MatchPhase.AwaitingPlayers => null,
                _ => throw new ArgumentOutOfRangeException(nameof(matchView)),
            };

            return phaseScreen;
        }

        internal ScreenId? Open()
        {
            _placementRequest.Forget();
            ScreenId? redirect = _playerSession.CurrentMatchView is null ? ScreenId.MainMenu : null;

            return redirect;
        }

        internal bool Place(MatchCell destinationCell)
        {
            MatchView? matchView = _playerSession.CurrentMatchView;
            bool canPlace = false;
            if ((matchView is not null) && !_placementRequest.IsWaiting && IsViewerPlacing(matchView))
            {
                canPlace = true;
                MatchPiece placedPiece = matchView.Phase == MatchPhase.ButterflyPlacement ? MatchPiece.Butterfly : MatchPiece.Caterpillar;
                _placementRequest.Start(_gameSessionConnection.PlacePieceAsync(new PiecePlacement(placedPiece, destinationCell)));
            }

            return canPlace;
        }

        internal Notice? TakeNotice()
        {
            FinishedRequest<MatchActionResult>? finishedPlacement = _placementRequest.TakeFinished();
            Notice? notice = null;
            if ((finishedPlacement is not null) && !finishedPlacement.IsSuccessful)
            {
                notice = Notice.CreateServerError();
            }
            else if ((finishedPlacement is not null) && (finishedPlacement.Reply != MatchActionResult.Applied))
            {
                notice = Notice.CreateTitle(LookUpPlacementRejectionKey(finishedPlacement.Reply));
            }

            return notice;
        }

        private static string LookUpPlacementRejectionKey(MatchActionResult placementRejection)
        {
            if (!_rejectionKeysByResult.TryGetValue(placementRejection, out string? rejectionKey))
            {
                throw new ArgumentOutOfRangeException(nameof(placementRejection));
            }

            return rejectionKey;
        }
    }
}

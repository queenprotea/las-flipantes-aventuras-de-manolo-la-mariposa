using System;
using System.Collections.Generic;
using System.Linq;

using Game.Contracts;

using Torres.Client.Connection;
using Torres.Client.Session;
using Torres.Client.Threading;

namespace Torres.Client.Flows
{
    internal sealed class FriendsFlow
    {
        private readonly IGameSessionConnection _gameSessionConnection;
        private readonly PlayerSession _playerSession;
        private readonly TimeSpan _friendshipListRefreshPeriod;
        private readonly PendingRequest<FriendshipListResponse> _friendshipListRequest = new PendingRequest<FriendshipListResponse>();
        private readonly PlayerSearch _playerSearch;
        private readonly PendingRequest<FriendRequestResult> _friendRequest = new PendingRequest<FriendRequestResult>();
        private readonly PendingRequest<FriendRequestResponseResult> _responseRequest = new PendingRequest<FriendRequestResponseResult>();
        private readonly PendingRequest<FriendRemovalResult> _removalRequest = new PendingRequest<FriendRemovalResult>();

        private TimeSpan _sinceFriendshipRefresh;
        private bool _needsRender;
        private string? _failureKey;
        private bool _showsSentRequests;

        internal FriendsFlow(IGameSessionConnection gameSessionConnection, PlayerSession playerSession, TimeSpan friendshipListRefreshPeriod)
        {
            _gameSessionConnection = gameSessionConnection;
            _playerSession = playerSession;
            _playerSearch = new PlayerSearch(gameSessionConnection, playerSession);
            _friendshipListRefreshPeriod = friendshipListRefreshPeriod;
        }

        internal FriendshipListResponse Friendships { get; private set; } = CreateEmptyFriendshipList();

        internal PlayerSearchResponse? SearchResult => _playerSearch.Result;

        internal static ScreenId FindScreenToGoBack()
        {
            ScreenId nextScreen = ScreenId.MainMenu;

            return nextScreen;
        }

        internal bool Open()
        {
            ForgetRequests();
            Friendships = CreateEmptyFriendshipList();
            _playerSearch.Clear();
            bool canOpen = _playerSession.HasAccount && _gameSessionConnection.IsSessionOpen;
            if (canOpen)
            {
                StartFriendshipListRequest();
            }

            return canOpen;
        }

        internal void Advance(TimeSpan elapsedTime)
        {
            _sinceFriendshipRefresh += elapsedTime;
            bool isRefreshDue = (_sinceFriendshipRefresh >= _friendshipListRefreshPeriod) && !_friendshipListRequest.IsWaiting;
            if (isRefreshDue)
            {
                StartFriendshipListRequest();
            }
        }

        internal FriendsOutcome? TakeOutcome()
        {
            FollowFriendshipListRequest();
            FollowSearch();
            FollowFriendRequest();
            FollowResponse();
            FollowRemoval();
            FriendsOutcome? outcome = null;
            if (_needsRender || (_failureKey is not null) || _showsSentRequests)
            {
                outcome = new FriendsOutcome(_needsRender, _failureKey, _showsSentRequests);
            }

            _needsRender = false;
            _failureKey = null;
            _showsSentRequests = false;

            return outcome;
        }

        internal string? Search(string typedUsername)
        {
            string? errorKey = _playerSearch.Search(typedUsername);

            return errorKey;
        }

        internal void ClearSearch()
        {
            _playerSearch.Clear();
            if (!_friendshipListRequest.IsWaiting)
            {
                StartFriendshipListRequest();
            }
        }

        internal void SendFriendRequest(int targetPlayerId)
        {
            bool canSend = _gameSessionConnection.IsSessionOpen && !_friendRequest.IsWaiting;
            if (canSend)
            {
                _friendRequest.Start(_gameSessionConnection.SendFriendRequestAsync(targetPlayerId));
            }
        }

        internal void AcceptFriendRequest(int requesterPlayerId)
        {
            bool canAccept = _gameSessionConnection.IsSessionOpen && !_responseRequest.IsWaiting;
            if (canAccept)
            {
                _responseRequest.Start(_gameSessionConnection.AcceptFriendRequestAsync(requesterPlayerId));
            }
        }

        internal void RejectFriendRequest(int requesterPlayerId)
        {
            bool canReject = _gameSessionConnection.IsSessionOpen && !_responseRequest.IsWaiting;
            if (canReject)
            {
                _responseRequest.Start(_gameSessionConnection.RejectFriendRequestAsync(requesterPlayerId));
            }
        }

        internal void RemoveFriend(int friendPlayerId)
        {
            bool canRemove = _gameSessionConnection.IsSessionOpen && !_removalRequest.IsWaiting;
            if (canRemove)
            {
                _removalRequest.Start(_gameSessionConnection.RemoveFriendAsync(friendPlayerId));
            }
        }

        private static FriendshipListResponse CreateEmptyFriendshipList()
        {
            var emptyFriendships = new FriendshipListResponse
            {
                Friends = new List<PlayerSummary>(),
                ReceivedRequests = new List<PlayerSummary>(),
                SentRequests = new List<PlayerSummary>(),
            };

            return emptyFriendships;
        }

        private static bool ShowsSameRows(FriendshipListResponse shownFriendships, FriendshipListResponse receivedFriendships)
        {
            bool showsSameRows = ShowsSameRows(shownFriendships.Friends, receivedFriendships.Friends)
                && ShowsSameRows(shownFriendships.ReceivedRequests, receivedFriendships.ReceivedRequests)
                && ShowsSameRows(shownFriendships.SentRequests, receivedFriendships.SentRequests);

            return showsSameRows;
        }

        private static bool ShowsSameRows(IEnumerable<PlayerSummary> shownPlayers, IEnumerable<PlayerSummary> receivedPlayers)
        {
            bool hasSamePlayers = shownPlayers.Select(player => player.PlayerId)
                .SequenceEqual(receivedPlayers.Select(player => player.PlayerId));
            bool hasSameConnectionStatus = shownPlayers.Select(player => player.IsOnline)
                .SequenceEqual(receivedPlayers.Select(player => player.IsOnline));
            bool showsSameRows = hasSamePlayers && hasSameConnectionStatus;

            return showsSameRows;
        }

        private void FollowFriendshipListRequest()
        {
            FinishedRequest<FriendshipListResponse>? finishedFriendshipRequest = _friendshipListRequest.TakeFinished();
            if (finishedFriendshipRequest is null)
            {
                return;
            }

            if (finishedFriendshipRequest.IsSuccessful && (finishedFriendshipRequest.Reply is FriendshipListResponse receivedFriendships))
            {
                _needsRender |= !ShowsSameRows(Friendships, receivedFriendships);
                Friendships = receivedFriendships;
            }
            else
            {
                Fail(finishedFriendshipRequest.HasServerAnswered);
            }
        }

        private void FollowSearch()
        {
            PlayerSearchUpdate searchUpdate = _playerSearch.TakeUpdate();
            if (searchUpdate == PlayerSearchUpdate.ResultChanged)
            {
                _needsRender = true;
            }
            else if (searchUpdate == PlayerSearchUpdate.Failed)
            {
                Fail(_playerSearch.HasServerAnswered);
            }
        }

        private void FollowFriendRequest()
        {
            FinishedRequest<FriendRequestResult>? finishedRequest = _friendRequest.TakeFinished();
            if (finishedRequest is null)
            {
                return;
            }

            if (finishedRequest.IsSuccessful)
            {
                FollowFriendRequestResult(finishedRequest.Reply);
            }
            else
            {
                Fail(finishedRequest.HasServerAnswered);
            }
        }

        private void FollowFriendRequestResult(FriendRequestResult requestResult)
        {
            switch (requestResult)
            {
                case FriendRequestResult.Sent:
                    _playerSearch.Clear();
                    _showsSentRequests = true;
                    StartFriendshipListRequest();
                    break;

                case FriendRequestResult.AlreadyFriends:

                case FriendRequestResult.RequestAlreadyPending:
                    _playerSearch.Repeat();
                    StartFriendshipListRequest();
                    break;

                case FriendRequestResult.PlayerNotFound:
                    _playerSearch.ShowNotFound();
                    _needsRender = true;
                    break;

                case FriendRequestResult.DatabaseUnavailable:
                    Fail(true);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(requestResult), requestResult, null);
            }
        }

        private void FollowResponse()
        {
            FinishedRequest<FriendRequestResponseResult>? finishedResponse = _responseRequest.TakeFinished();
            if (finishedResponse is null)
            {
                return;
            }

            bool isAnswered = finishedResponse.IsSuccessful
                && (finishedResponse.Reply != FriendRequestResponseResult.DatabaseUnavailable);
            if (isAnswered)
            {
                StartFriendshipListRequest();
            }
            else
            {
                Fail(finishedResponse.IsSuccessful || finishedResponse.HasServerAnswered);
            }
        }

        private void FollowRemoval()
        {
            FinishedRequest<FriendRemovalResult>? finishedRemoval = _removalRequest.TakeFinished();
            if (finishedRemoval is null)
            {
                return;
            }

            bool isRemoved = finishedRemoval.IsSuccessful
                && (finishedRemoval.Reply != FriendRemovalResult.DatabaseUnavailable);
            if (isRemoved)
            {
                StartFriendshipListRequest();
            }
            else
            {
                Fail(finishedRemoval.IsSuccessful || finishedRemoval.HasServerAnswered);
            }
        }

        private void StartFriendshipListRequest()
        {
            _sinceFriendshipRefresh = TimeSpan.Zero;
            if (_gameSessionConnection.IsSessionOpen)
            {
                _friendshipListRequest.Forget();
                _friendshipListRequest.Start(_gameSessionConnection.GetFriendshipListAsync());
            }
        }

        private void Fail(bool hasServerAnswered)
        {
            ForgetRequests();
            _failureKey = Notice.ChooseFailureKey(hasServerAnswered);
        }

        internal void ForgetRequests()
        {
            _friendshipListRequest.Forget();
            _playerSearch.Forget();
            _friendRequest.Forget();
            _responseRequest.Forget();
            _removalRequest.Forget();
        }
    }
}

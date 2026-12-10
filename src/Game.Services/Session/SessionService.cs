using System;
using System.Globalization;
using System.Threading.Tasks;

using Game.Contracts;
using Game.Persistence;

using log4net;

using Npgsql;

namespace Game.Services
{
    public sealed class SessionService : ISessionService
    {
        private const string AccountMissingMessage = "Player {0} tried to open a session, but the account is no longer in the database.";
        private const string AccountCheckFailedMessage = "The account of player {0} could not be checked while opening a session; the session is opened anyway.";

        private static readonly ILog _log = LogManager.GetLogger(typeof(SessionService));

        private readonly SessionRegistry _sessionRegistry;
        private readonly SessionTokenIssuer _sessionTokenIssuer;
        private readonly RoomService _roomService;
        private readonly MatchService _matchService;
        private readonly AvatarUploadRegistry _avatarUploadRegistry;
        private readonly KeepAliveTiming _keepAliveTiming;
        private readonly IPlayerRepository _playerRepository;

        public SessionService(SessionRegistry sessionRegistry, SessionTokenIssuer sessionTokenIssuer, RoomService roomService, MatchService matchService, AvatarUploadRegistry avatarUploadRegistry, KeepAliveTiming keepAliveTiming, IPlayerRepository playerRepository)
        {
            _sessionRegistry = sessionRegistry;
            _sessionTokenIssuer = sessionTokenIssuer;
            _roomService = roomService;
            _matchService = matchService;
            _avatarUploadRegistry = avatarUploadRegistry;
            _keepAliveTiming = keepAliveTiming;
            _playerRepository = playerRepository;
        }

        public async Task<OpenSessionResult> OpenSessionAsync(string sessionToken)
        {
            SessionTokenReading tokenReading = string.IsNullOrWhiteSpace(sessionToken)
                ? new SessionTokenReading(SessionTokenStatus.Invalid, 0, string.Empty, false)
                : CheckMatchSeat(_sessionTokenIssuer.Read(sessionToken));
            bool isAccountMissing = (tokenReading.Status == SessionTokenStatus.Valid) && !tokenReading.IsGuest && await IsAccountMissingAsync(tokenReading.OwnerId);
            OpenSessionResult opening = isAccountMissing
                ? new OpenSessionResult { Status = OpenSessionStatus.AccountNotFound }
                : AnswerToken(tokenReading);

            return opening;
        }

        public void KeepAlive()
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            caller?.MarkAlive();
        }

        public async Task<CloseSessionResult> CloseSessionAsync()
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            if (caller is not null)
            {
                _sessionRegistry.Close(caller);
                _avatarUploadRegistry.DiscardForClosedSession(caller.Owner.OwnerId);
                await _roomService.LeaveForClosedSessionAsync(caller.Owner.OwnerId);
            }

            return CloseSessionResult.SessionClosed;
        }

        private OpenSessionResult AnswerToken(SessionTokenReading tokenReading)
        {
            OpenSessionResult opening = tokenReading.Status switch
            {
                SessionTokenStatus.Valid => OpenFor(CreateSessionOwner(tokenReading)),
                SessionTokenStatus.Invalid => new OpenSessionResult { Status = OpenSessionStatus.InvalidSessionToken },
                SessionTokenStatus.Expired => new OpenSessionResult { Status = OpenSessionStatus.SessionTokenExpired },
                _ => throw new ArgumentOutOfRangeException(nameof(tokenReading)),
            };

            return opening;
        }

        private async Task<bool> IsAccountMissingAsync(int playerId)
        {
            bool isAccountMissing = false;
            try
            {
                Player? storedPlayer = await _playerRepository.FindByIdAsync(playerId);
                isAccountMissing = storedPlayer is null;
            }
            catch (NpgsqlException exception)
            {
                _log.Warn(string.Format(CultureInfo.InvariantCulture, AccountCheckFailedMessage, playerId), exception);
            }

            if (isAccountMissing)
            {
                _log.WarnFormat(CultureInfo.InvariantCulture, AccountMissingMessage, playerId);
            }

            return isAccountMissing;
        }

        private static SessionOwner CreateSessionOwner(SessionTokenReading tokenReading)
        {
            SessionOwner owner = tokenReading.IsGuest
                ? SessionOwner.ForGuest(tokenReading.OwnerId, tokenReading.DisplayName)
                : SessionOwner.ForPlayer(tokenReading.OwnerId, tokenReading.DisplayName);

            return owner;
        }

        private SessionTokenReading CheckMatchSeat(SessionTokenReading tokenReading)
        {
            bool isSeatGone = (tokenReading.Status == SessionTokenStatus.Valid)
                && (tokenReading.MatchId is int matchId)
                && !_matchService.HoldsSeatIn(tokenReading.OwnerId, matchId);
            SessionTokenReading checkedReading = isSeatGone ? tokenReading with { Status = SessionTokenStatus.Expired } : tokenReading;

            return checkedReading;
        }

        private OpenSessionResult OpenFor(SessionOwner owner)
        {
            _sessionRegistry.Open(owner);
            var opening = new OpenSessionResult
            {
                Status = OpenSessionStatus.SessionOpened,
                Identity = new SessionIdentity
                {
                    DisplayName = owner.DisplayName,
                    IsGuest = owner.IsGuest,
                    PlayerId = owner.IsGuest ? null : owner.OwnerId,
                },
                CurrentRoom = _roomService.Reattach(owner.OwnerId),
                CurrentMatch = _matchService.FindSeating(owner.OwnerId),
                KeepAlivePeriodSeconds = (int)_keepAliveTiming.Period.TotalSeconds,
            };

            return opening;
        }
    }
}

using System;
using System.Threading.Tasks;

using Game.Contracts;
using Game.Persistence;

using Microsoft.Extensions.Time.Testing;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class SessionServiceTests
    {
        private const int MatchId = 5;
        private const string UnsignedToken = "esto-no-es-un-token";

        private static readonly TimeSpan _afterTheSessionLifetime = TimeSpan.FromMinutes(6);
        private static readonly TimeSpan _matchTokenLifetime = TimeSpan.FromMinutes(10);

        private readonly FakeTimeProvider _fakeTimeProvider = new FakeTimeProvider();
        private readonly CallerSessions _callerSessions = new CallerSessions();
        private readonly RecordingPlayerRepository _playerRepository = new RecordingPlayerRepository();
        private readonly SessionTokenIssuer _tokenIssuer;
        private readonly RoomService _roomService;
        private readonly MatchService _matchService;
        private readonly AvatarUploadRegistry _avatarUploadRegistry;
        private readonly SessionService _sessionService;

        public SessionServiceTests()
        {
            var roomRegistry = new RoomRegistry();
            _roomService = SampleServices.CreateRoomService(_callerSessions, roomRegistry, _fakeTimeProvider);
            _matchService = SampleServices.CreateMatchService(_callerSessions, new RoomSetup(roomRegistry, _roomService), _fakeTimeProvider);
            _avatarUploadRegistry = SampleServices.CreateAvatarUploadRegistry(_callerSessions, _fakeTimeProvider);
            _tokenIssuer = new SessionTokenIssuer(SampleServices.SigningKey, _fakeTimeProvider);
            _sessionService = CreateSessionService(_playerRepository);
            _callerSessions.ActAs(SamplePlayers.Ana);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAnEmptyToken_ReturnsInvalidSessionToken()
        {
            OpenSessionResult opening = await _sessionService.OpenSessionAsync(string.Empty);

            Assert.Equal(OpenSessionStatus.InvalidSessionToken, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAnUnsignedToken_ReturnsInvalidSessionToken()
        {
            OpenSessionResult opening = await _sessionService.OpenSessionAsync(UnsignedToken);

            Assert.Equal(OpenSessionStatus.InvalidSessionToken, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAValidPlayerToken_ReturnsSessionOpened()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Equal(OpenSessionStatus.SessionOpened, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAValidPlayerToken_ReturnsThePlayerId()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Equal(SamplePlayers.AnaId, opening.Identity?.PlayerId);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAValidPlayerToken_RegistersTheSession()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);

            await _sessionService.OpenSessionAsync(sessionToken);

            bool hasOpenSession = _callerSessions.Registry.HasOpenSession(SamplePlayers.AnaId);
            Assert.True(hasOpenSession);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAValidGuestToken_MarksTheIdentityAsGuest()
        {
            string sessionToken = _tokenIssuer.IssueForGuest(SamplePlayers.CaroGuestId, SamplePlayers.CaroAlias);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            bool? isGuest = opening.Identity?.IsGuest;
            Assert.True(isGuest);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAValidGuestToken_LeavesNoPlayerId()
        {
            string sessionToken = _tokenIssuer.IssueForGuest(SamplePlayers.CaroGuestId, SamplePlayers.CaroAlias);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Null(opening.Identity?.PlayerId);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAnExpiredToken_ReturnsSessionTokenExpired()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);
            _fakeTimeProvider.Advance(_afterTheSessionLifetime);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Equal(OpenSessionStatus.SessionTokenExpired, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAMatchTokenOfASeatThatIsGone_ReturnsSessionTokenExpired()
        {
            string matchToken = _tokenIssuer.IssueForMatch(MatchId, SamplePlayers.Ana, _matchTokenLifetime);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(matchToken);

            Assert.Equal(OpenSessionStatus.SessionTokenExpired, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithAValidPlayerToken_ReturnsTheKeepAlivePeriod()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Equal(SampleServices.KeepAlivePeriodSeconds, opening.KeepAlivePeriodSeconds);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_OfAnAccountThatIsGone_ReturnsAccountNotFound()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);
            _playerRepository.Players.Clear();

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Equal(OpenSessionStatus.AccountNotFound, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_OfAGuestWithoutAccounts_ReturnsSessionOpened()
        {
            string sessionToken = _tokenIssuer.IssueForGuest(SamplePlayers.CaroGuestId, SamplePlayers.CaroAlias);
            _playerRepository.Players.Clear();

            OpenSessionResult opening = await _sessionService.OpenSessionAsync(sessionToken);

            Assert.Equal(OpenSessionStatus.SessionOpened, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithTheDatabaseDown_ReturnsSessionOpened()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);
            SessionService sessionServiceWithoutDatabase = CreateSessionService(new FailingPlayerRepository());

            OpenSessionResult opening = await sessionServiceWithoutDatabase.OpenSessionAsync(sessionToken);

            Assert.Equal(OpenSessionStatus.SessionOpened, opening.Status);
        }

        [Fact]
        public async Task Test_OpenSessionAsync_WithoutThePlayerTable_ReturnsSessionOpened()
        {
            string sessionToken = _tokenIssuer.Issue(SamplePlayers.AnaId, SamplePlayers.AnaUsername);
            SessionService sessionServiceWithoutTable = CreateSessionService(new FailingPlayerRepository(SampleDatabaseFailures.CreateMissingTable()));

            OpenSessionResult opening = await sessionServiceWithoutTable.OpenSessionAsync(sessionToken);

            Assert.Equal(OpenSessionStatus.SessionOpened, opening.Status);
        }

        [Fact]
        public void Test_KeepAlive_WithoutSession_DoesNotFail()
        {
            Exception? keepAliveFailure = Record.Exception(_sessionService.KeepAlive);

            Assert.Null(keepAliveFailure);
        }

        [Fact]
        public async Task Test_CloseSessionAsync_WithoutSession_ReturnsSessionClosed()
        {
            CloseSessionResult closing = await _sessionService.CloseSessionAsync();

            Assert.Equal(CloseSessionResult.SessionClosed, closing);
        }

        [Fact]
        public async Task Test_CloseSessionAsync_WithAnOpenSession_ClosesIt()
        {
            _callerSessions.Open(SamplePlayers.Ana);

            await _sessionService.CloseSessionAsync();

            bool hasOpenSession = _callerSessions.Registry.HasOpenSession(SamplePlayers.AnaId);
            Assert.False(hasOpenSession);
        }

        private SessionService CreateSessionService(IPlayerRepository playerRepository)
        {
            var sessionService = new SessionService(_callerSessions.Registry, _tokenIssuer, _roomService, _matchService, _avatarUploadRegistry, SampleServices.KeepAliveTiming, playerRepository);

            return sessionService;
        }
    }
}

using System;
using System.Collections.Generic;
using System.ServiceModel;

using Game.Contracts;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

using Myra;
using Myra.Graphics2D.UI;

using Torres.Client.Avatars;
using Torres.Client.Connection;
using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.Screens;
using Torres.Client.Session;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client
{
    internal sealed class TorresGame : Microsoft.Xna.Framework.Game
    {
        private const int FirstRoundNumber = 1;

        private readonly GraphicsDeviceManager _graphicsDeviceManager;
        private readonly ClientSettings _clientSettings;
        private readonly LanguagePreference _languagePreference = new LanguagePreference();
        private readonly PlayerSession _playerSession = new PlayerSession();
        private readonly Dictionary<ScreenId, Screen> _screensById = new Dictionary<ScreenId, Screen>();
        private readonly MainMenuScreen _mainMenuScreen;
        private readonly StartupScreen _startupScreen;
        private readonly GameSessionConnection _gameSessionConnection;
        private readonly ChannelFactory<IServerStatusService> _statusChannelFactory;
        private readonly ChannelFactory<IAccountService> _accountChannelFactory;
        private readonly ChannelFactory<IRankingService> _rankingChannelFactory;
        private readonly DoomLauncher _doomLauncher;
        private readonly WidgetScaler _widgetScaler = new WidgetScaler();

        private MatchScreen? _matchScreen;
        private MatchPause? _matchPause;
        private DisconnectionScreen? _disconnectionScreen;
        private ConnectionLostScreen? _connectionLostScreen;
        private ResumeScreen? _resumeScreen;
        private RoomScreen? _roomScreen;
        private InitialPlacementScreen? _initialPlacementScreen;
        private Panel? _screenContainer;
        private VerticalStackPanel? _layoutRoot;
        private Desktop? _desktop;
        private MenuHeaderView? _menuHeaderView;
        private PlankBackdrop? _plankBackdrop;
        private LoginScreen? _loginScreen;
        private PasswordRecoveryScreen? _passwordRecoveryScreen;
        private GuestAccessScreen? _guestAccessScreen;
        private ProfileScreen? _profileScreen;
        private AvatarCache? _avatarCache;
        private OwnProfileFlow? _ownProfileFlow;
        private ScreenId _openScreen = ScreenId.Startup;
        private bool _isMatchReturnPending;
        private string _appliedUICultureName = string.Empty;
        private KeyboardState _previousKeyboardState;
        private Point _windowedClientSize = new Point(Sizes.WindowWidth, Sizes.WindowHeight);

        internal TorresGame(ClientSettings clientSettings)
        {
            _clientSettings = clientSettings;
            _graphicsDeviceManager = new GraphicsDeviceManager(this);
            _graphicsDeviceManager.PreferredBackBufferWidth = Sizes.WindowWidth;
            _graphicsDeviceManager.PreferredBackBufferHeight = Sizes.WindowHeight;
            _graphicsDeviceManager.HardwareModeSwitch = false;

            _graphicsDeviceManager.GraphicsProfile = GraphicsProfile.HiDef;
            IsMouseVisible = true;
            Window.AllowUserResizing = true;
            Window.ClientSizeChanged += WindowOnClientSizeChanged;

            _statusChannelFactory = new ChannelFactory<IServerStatusService>(
                NetTcpBindingFactory.CreateBinding(),
                clientSettings.CreateEndpointAddress(clientSettings.ServicePaths.ServerStatus));
            _accountChannelFactory = new ChannelFactory<IAccountService>(
                NetTcpBindingFactory.CreateBinding(),
                clientSettings.CreateEndpointAddress(clientSettings.ServicePaths.Account));
            _rankingChannelFactory = new ChannelFactory<IRankingService>(
                NetTcpBindingFactory.CreateBinding(),
                clientSettings.CreateEndpointAddress(clientSettings.ServicePaths.Ranking));
            clientSettings.TrustServerCertificate(_statusChannelFactory);
            clientSettings.TrustServerCertificate(_accountChannelFactory);
            clientSettings.TrustServerCertificate(_rankingChannelFactory);

            _gameSessionConnection = new GameSessionConnection(clientSettings);
            _doomLauncher = new DoomLauncher(clientSettings);
            _mainMenuScreen = new MainMenuScreen(_languagePreference, new MainMenuFlow(_gameSessionConnection, _playerSession));
            _startupScreen = new StartupScreen(new StartupFlow(new ServerStatusConnection(_statusChannelFactory)));
        }

        protected override void Initialize()
        {
            _languagePreference.StartLoadingSavedPreference();
            _appliedUICultureName = _languagePreference.CurrentLanguage.UICultureName;
            MyraEnvironment.Game = this;
            WindowSizeLimit.ApplyMinimum(Window, Sizes.WindowWidth, Sizes.WindowHeight);

            var avatarCache = new AvatarCache(GraphicsDevice, _gameSessionConnection);
            _avatarCache = avatarCache;
            _ownProfileFlow = new OwnProfileFlow(_gameSessionConnection, _playerSession);
            RegisterScreens(avatarCache);

            _menuHeaderView = new MenuHeaderView(avatarCache);
            _plankBackdrop = new PlankBackdrop();
            _screenContainer = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };

            var layoutRoot = new VerticalStackPanel
            {
                Padding = Metrics.ScreenPadding,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            layoutRoot.Widgets.Add(_menuHeaderView.Root);
            layoutRoot.Widgets.Add(_screenContainer);
            _layoutRoot = layoutRoot;
            StackPanel.SetProportionType(_screenContainer, ProportionType.Fill);

            _desktop = new Desktop();
            _desktop.HasExternalTextInput = true;
            var windowRoot = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            windowRoot.Widgets.Add(_plankBackdrop);
            windowRoot.Widgets.Add(layoutRoot);
            _desktop.Root = windowRoot;
            Window.TextInput += WindowOnTextInput;
            ShowScreen(ScreenId.Startup);
            base.Initialize();
        }

        private void RegisterScreens(AvatarCache avatarCache)
        {
            _screensById.Add(ScreenId.Startup, _startupScreen);
            _screensById.Add(ScreenId.MainMenu, _mainMenuScreen);
            _screensById.Add(ScreenId.Language, new LanguageScreen(_languagePreference));
            _loginScreen = new LoginScreen(new LoginFlow(new AccountConnection(_accountChannelFactory), _gameSessionConnection, _playerSession));
            _screensById.Add(ScreenId.Login, _loginScreen);
            _screensById.Add(ScreenId.Register, new RegisterScreen(new RegisterFlow(new AccountConnection(_accountChannelFactory), _gameSessionConnection, _playerSession)));
            _passwordRecoveryScreen = new PasswordRecoveryScreen(new PasswordRecoveryFlow(new AccountConnection(_accountChannelFactory)));
            _screensById.Add(ScreenId.PasswordRecovery, _passwordRecoveryScreen);
            _guestAccessScreen = new GuestAccessScreen(new GuestAccessFlow(new AccountConnection(_accountChannelFactory), _gameSessionConnection, _playerSession));
            _screensById.Add(ScreenId.GuestAccess, _guestAccessScreen);
            _profileScreen = new ProfileScreen(new ProfileFlow(_gameSessionConnection, _playerSession, avatarCache), new AccountDeletionFlow(_gameSessionConnection), avatarCache);
            _screensById.Add(ScreenId.Profile, _profileScreen);
            _screensById.Add(ScreenId.Rooms, new RoomsScreen(new RoomsFlow(_gameSessionConnection, _playerSession)));
            _matchPause = new MatchPause(GraphicsDevice);
            var pauseCards = new PauseCardFactory(_matchPause.VolumeTextures, _matchPause.FigureIcons);
            _matchScreen = new MatchScreen(GraphicsDevice, new MatchFlow(_gameSessionConnection, _playerSession), new ForfeitFlow(_gameSessionConnection, _playerSession), new ChatFlow(_gameSessionConnection, _playerSession), _matchPause);
            _screensById.Add(ScreenId.Match, _matchScreen);
            _screensById.Add(ScreenId.GlobalRanking, new GlobalRankingScreen(new GlobalRankingFlow(new RankingConnection(_rankingChannelFactory), _playerSession)));
            _screensById.Add(ScreenId.CreateRoom, new CreateRoomScreen(new CreateRoomFlow(_gameSessionConnection, _playerSession)));
            _screensById.Add(ScreenId.Friends, new FriendsScreen(new FriendsFlow(_gameSessionConnection, _playerSession, _clientSettings.FriendshipListRefreshPeriod), avatarCache));
            _screensById.Add(ScreenId.Invitations, new InvitationsScreen(new InvitationsFlow(_gameSessionConnection, _playerSession), avatarCache));
            _roomScreen = new RoomScreen(new RoomFlow(_gameSessionConnection, _playerSession), new ChatFlow(_gameSessionConnection, _playerSession), avatarCache);
            _screensById.Add(ScreenId.Room, _roomScreen);
            _screensById.Add(ScreenId.InvitePlayers, new InvitePlayersScreen(new InvitePlayersFlow(_gameSessionConnection, _playerSession, _clientSettings.InvitationStateRefreshPeriod), avatarCache));
            _screensById.Add(ScreenId.History, new HistoryScreen(new HistoryFlow(_gameSessionConnection, _playerSession)));
            _screensById.Add(ScreenId.MatchDetail, new MatchDetailScreen(new MatchDetailFlow(_gameSessionConnection, _playerSession)));
            _screensById.Add(ScreenId.MatchPreparation, new MatchPreparationScreen(new MatchSummaryFlow(_playerSession), _matchPause, pauseCards));
            _initialPlacementScreen = new InitialPlacementScreen(GraphicsDevice, new InitialPlacementFlow(_gameSessionConnection, _playerSession), new ForfeitFlow(_gameSessionConnection, _playerSession), new ChatFlow(_gameSessionConnection, _playerSession), _doomLauncher, _matchPause);
            _screensById.Add(ScreenId.InitialPlacement, _initialPlacementScreen);
            _screensById.Add(ScreenId.RoundSummary, new RoundSummaryScreen(new MatchSummaryFlow(_playerSession), _matchPause, pauseCards));
            _screensById.Add(ScreenId.Result, new ResultScreen(new MatchSummaryFlow(_playerSession), _matchPause, pauseCards));
            _disconnectionScreen = new DisconnectionScreen(new DisconnectionFlow(_gameSessionConnection, _playerSession), _matchPause, pauseCards);
            _screensById.Add(ScreenId.Disconnection, _disconnectionScreen);
            _connectionLostScreen = new ConnectionLostScreen(new DisconnectionFlow(_gameSessionConnection, _playerSession));
            _screensById.Add(ScreenId.ConnectionLost, _connectionLostScreen);
            _resumeScreen = new ResumeScreen(new ResumeFlow(_gameSessionConnection, _playerSession), _matchPause, pauseCards);
            _screensById.Add(ScreenId.Resume, _resumeScreen);
            _screensById.Add(ScreenId.MatchInProgress, new MatchInProgressScreen(new MatchInProgressFlow(_gameSessionConnection, _playerSession), _matchPause, pauseCards));
        }

        protected override void Update(GameTime gameTime)
        {
            _languagePreference.Update();
            _gameSessionConnection.CheckConnection(gameTime);
            FollowGameSession();
            _ownProfileFlow?.Follow();
            _avatarCache?.Update();
            _menuHeaderView?.Update(_playerSession.DisplayName, _playerSession.AvatarReference);
            Screen openScreen = _screensById[_openScreen];
            openScreen.Update(gameTime);
            FollowWindowScale(openScreen);
            Window.Title = LocalizedText.Get(TextKeys.Common.WindowTitle);

            KeyboardState keyboardState = Keyboard.GetState();
            FollowLanguageChange();
            FollowFullScreenKey(keyboardState);
            FollowNavigation(openScreen);
            FollowMatchReturn();
            _previousKeyboardState = keyboardState;
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            _screensById[_openScreen].RenderScene();
            GraphicsDevice.Clear(Theme.Surface);
            _desktop?.Render();
            base.Draw(gameTime);
        }

        protected override void UnloadContent()
        {
            Window.TextInput -= WindowOnTextInput;
            Window.ClientSizeChanged -= WindowOnClientSizeChanged;
            _matchScreen?.Dispose();
            _matchPause?.Dispose();
            _initialPlacementScreen?.Dispose();
            _avatarCache?.Dispose();
            MenuLook.ReleaseTextures();
            base.UnloadContent();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _gameSessionConnection.CloseSessionAndFactory();
                _statusChannelFactory.Abort();
                _accountChannelFactory.Abort();
                _rankingChannelFactory.Abort();
            }

            base.Dispose(disposing);
        }

        private void FollowGameSession()
        {
            if (_gameSessionConnection.TakeTerminationReason() is not null)
            {
                EndGameSession(TextKeys.Login.SignedInElsewhere);
            }
            else if (_gameSessionConnection.WasConnectionLost && _playerSession.IsPlayingMatch)
            {
                WaitForReconnection();
            }
            else if (_gameSessionConnection.WasConnectionLost)
            {
                WaitForReconnectionOutsideMatch();
            }
            else
            {
                TakeSessionNotices();
            }
        }

        private void TakeSessionNotices()
        {
            RoomChange? roomChange = _gameSessionConnection.TakeRoomChange();
            while (roomChange is not null)
            {
                ApplyRoomChange(roomChange);
                roomChange = _gameSessionConnection.TakeRoomChange();
            }

            MatchChange? matchChange = _gameSessionConnection.TakeMatchChange();
            while (matchChange is not null)
            {
                ApplyMatchChange(matchChange);
                matchChange = _gameSessionConnection.TakeMatchChange();
            }

            ChatMessage? chatMessage = _gameSessionConnection.TakeChatMessage();
            while (chatMessage is not null)
            {
                _playerSession.RoomChat.Add(chatMessage);
                chatMessage = _gameSessionConnection.TakeChatMessage();
            }

            RoomInvitation? roomInvitation = _gameSessionConnection.TakeRoomInvitation();
            while (roomInvitation is not null)
            {
                _playerSession.Invitations.Add(roomInvitation);
                roomInvitation = _gameSessionConnection.TakeRoomInvitation();
            }
        }

        private void WaitForReconnection()
        {
            _gameSessionConnection.AbortSessionChannel();
            _playerSession.LoseConnection(DateTime.UtcNow);
            _isMatchReturnPending = false;
            ShowScreen(ScreenId.Disconnection);
        }

        private void WaitForReconnectionOutsideMatch()
        {
            _gameSessionConnection.AbortSessionChannel();
            ShowScreen(ScreenId.ConnectionLost);
        }

        private void EndGameSession(string noticeKey)
        {
            LeaveEndedSession();
            _loginScreen?.ShowNotice(noticeKey);
        }

        private void LeaveEndedSession()
        {
            _gameSessionConnection.AbandonSession();
            _playerSession.End();
            ShowScreen(ScreenId.Login);
        }

        private void LogOut()
        {
            _gameSessionConnection.CloseSession();
            _playerSession.End();
            ShowScreen(ScreenId.Login);
        }

        private void ApplyRoomChange(RoomChange roomChange)
        {
            if (roomChange.Reason == RoomChangeReason.YouWereKicked)
            {
                _playerSession.LeaveRoom();
                ShowScreen(ScreenId.MainMenu);
                _mainMenuScreen.ShowNotice(TextKeys.Alerts.RemovedFromRoomTitle, TextKeys.Alerts.RemovedFromRoomBody, null);
            }
            else if (_playerSession.CurrentRoom is not null)
            {
                _playerSession.EnterRoom(roomChange.Room);
            }
        }

        private void ApplyMatchChange(MatchChange matchChange)
        {
            if (_playerSession.HasForfeitedMatch && (matchChange.Kind != MatchChangeKind.Started))
            {
                return;
            }

            _playerSession.ApplyMatchChange(matchChange);
            bool isFollowedByResumeScreen = (_openScreen == ScreenId.Resume) && (matchChange.MatchView.Phase == MatchPhase.AwaitingPlayers);
            if (matchChange.Kind == MatchChangeKind.Started)
            {
                ShowScreen(ScreenId.MatchPreparation);
            }
            else if (!IsMatchScreen(_openScreen) && !isFollowedByResumeScreen)
            {
                _isMatchReturnPending = true;
            }
        }

        private static bool IsMatchScreen(ScreenId screenId)
        {
            bool isMatchScreen = screenId is ScreenId.MatchPreparation or ScreenId.InitialPlacement or ScreenId.Match or ScreenId.RoundSummary or ScreenId.Result;

            return isMatchScreen;
        }

        private static ScreenId FindMatchScreen(MatchView matchView)
        {
            ScreenId matchScreen = matchView.Phase switch
            {
                MatchPhase.CaterpillarPlacement => ScreenId.InitialPlacement,
                MatchPhase.ButterflyPlacement when matchView.RoundNumber == FirstRoundNumber => ScreenId.InitialPlacement,
                MatchPhase.ButterflyPlacement => ScreenId.RoundSummary,
                MatchPhase.PlayerTurn => ScreenId.Match,
                MatchPhase.Finished => ScreenId.Result,
                MatchPhase.AwaitingPlayers => ScreenId.Resume,
                _ => throw new ArgumentOutOfRangeException(nameof(matchView)),
            };

            return matchScreen;
        }

        private void FollowMatchReturn()
        {
            bool isOnReturnableScreen = !IsMatchScreen(_openScreen) && (_openScreen is not ScreenId.Login and not ScreenId.GuestAccess);
            bool canReturn = _isMatchReturnPending && _playerSession.IsLoggedIn && isOnReturnableScreen;
            if (canReturn)
            {
                _isMatchReturnPending = false;
                ReturnToMatch();
            }
        }

        private void ReturnToMatch()
        {
            MatchView? matchView = _playerSession.CurrentMatchView;
            if ((matchView is not null) && PlayerSession.IsViewerRetired(matchView))
            {
                _playerSession.LeaveMatch();
                ShowRoomWithNotice(TextKeys.Room.RetiredFromMatchNotice);
            }
            else if (matchView is not null)
            {
                ShowScreen(FindMatchScreen(matchView));
            }
        }

        private void ShowRoomWithNotice(string noticeKey)
        {
            if (_playerSession.CurrentRoom is null)
            {
                ShowScreen(ScreenId.MainMenu);
                _mainMenuScreen.ShowTitleNotice(noticeKey);
            }
            else
            {
                ShowScreen(ScreenId.Room);
                _roomScreen?.ShowNotice(noticeKey);
            }
        }

        private void WindowOnTextInput(object? sender, TextInputEventArgs e)
        {
            _desktop?.OnChar(e.Character);
        }

        private void WindowOnClientSizeChanged(object? sender, EventArgs e)
        {
            if (_graphicsDeviceManager.IsFullScreen)
            {
                return;
            }

            Rectangle clientBounds = Window.ClientBounds;
            _graphicsDeviceManager.PreferredBackBufferWidth = clientBounds.Width;
            _graphicsDeviceManager.PreferredBackBufferHeight = clientBounds.Height;
        }

        private void FollowWindowScale(Screen openScreen)
        {
            if (_desktop?.Root is not Widget windowRoot)
            {
                return;
            }

            Rectangle clientBounds = Window.ClientBounds;
            float windowScale = UIScale.Compute(clientBounds.Width, clientBounds.Height, openScreen.DesignSize);
            _widgetScaler.Apply(windowRoot, windowScale);
        }

        private void FollowFullScreenKey(KeyboardState keyboardState)
        {
            if (keyboardState.IsKeyDown(Keys.F11) && _previousKeyboardState.IsKeyUp(Keys.F11))
            {
                ToggleFullScreen();
            }
        }

        private void ToggleFullScreen()
        {
            if (_graphicsDeviceManager.IsFullScreen)
            {
                _graphicsDeviceManager.PreferredBackBufferWidth = _windowedClientSize.X;
                _graphicsDeviceManager.PreferredBackBufferHeight = _windowedClientSize.Y;
            }
            else
            {
                _windowedClientSize = new Point(Window.ClientBounds.Width, Window.ClientBounds.Height);
                DisplayMode displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                _graphicsDeviceManager.PreferredBackBufferWidth = displayMode.Width;
                _graphicsDeviceManager.PreferredBackBufferHeight = displayMode.Height;
            }

            _graphicsDeviceManager.IsFullScreen = !_graphicsDeviceManager.IsFullScreen;
            _graphicsDeviceManager.ApplyChanges();
        }

        private void FollowLanguageChange()
        {
            if (_languagePreference.CurrentLanguage.UICultureName == _appliedUICultureName)
            {
                return;
            }

            _appliedUICultureName = _languagePreference.CurrentLanguage.UICultureName;
            _mainMenuScreen.FollowLanguage();
            if (_menuHeaderView is not null)
            {
                LanguageRefresher.Refresh(_menuHeaderView.Root);
            }

            foreach (Screen registeredScreen in _screensById.Values)
            {
                RefreshIfBuilt(registeredScreen);
            }
        }

        private static void RefreshIfBuilt(Screen registeredScreen)
        {
            if (!registeredScreen.IsBuilt)
            {
                return;
            }

            LanguageRefresher.Refresh(registeredScreen.Root);
        }

        private void FollowNavigation(Screen openScreen)
        {
            if (_mainMenuScreen.WasExitRequested || _startupScreen.WasExitRequested)
            {
                Exit();

                return;
            }

            FollowSessionRequests();
            FollowHeaderRequests();

            if (openScreen.RequestedScreen is ScreenId requestedScreen)
            {
                openScreen.RequestedScreen = null;
                ShowScreen(requestedScreen);
            }
        }

        private void FollowHeaderRequests()
        {
            if (_menuHeaderView is null)
            {
                return;
            }

            bool wasLogInRequested = _menuHeaderView.WasLogInRequested;
            bool wasProfileRequested = _menuHeaderView.WasProfileRequested;
            _menuHeaderView.ClearRequests();
            if (wasLogInRequested)
            {
                ShowScreen(ScreenId.Login);
            }

            if (wasProfileRequested)
            {
                ShowScreen(ScreenId.Profile);
            }
        }

        private void FollowSessionRequests()
        {
            if ((_profileScreen is not null) && _profileScreen.WasLogOutRequested)
            {
                _profileScreen.ClearRequests();
                LogOut();
            }

            if ((_profileScreen is not null) && _profileScreen.WasAccountDeleted)
            {
                _profileScreen.ClearRequests();
                LeaveEndedSession();
            }

            FollowDisconnectionRequests();
            FollowConnectionLostRequests();
            FollowResumeRequests();

            if ((_guestAccessScreen is not null) && _guestAccessScreen.WasServerUnreachable)
            {
                _guestAccessScreen.ClearRequests();
                ShowScreen(ScreenId.Login);
                _loginScreen?.ShowNotice(TextKeys.Common.ServerErrorTitle);
            }

            FollowPasswordRecovery();
        }

        private void FollowPasswordRecovery()
        {
            if (_passwordRecoveryScreen is null)
            {
                return;
            }

            if (_passwordRecoveryScreen.WasServerUnreachable)
            {
                string failureNoticeKey = _passwordRecoveryScreen.FailureNoticeKey;
                _passwordRecoveryScreen.ClearRequests();
                ShowScreen(ScreenId.Login);
                _loginScreen?.ShowNotice(failureNoticeKey);
            }
            else if (_passwordRecoveryScreen.WasPasswordReset)
            {
                _passwordRecoveryScreen.ClearRequests();
                ShowScreen(ScreenId.Login);
                _loginScreen?.ShowConfirmation(TextKeys.Login.PasswordChanged);
            }
        }

        private void FollowDisconnectionRequests()
        {
            if (_disconnectionScreen is null)
            {
                return;
            }

            if (_disconnectionScreen.WasExitRequested)
            {
                _disconnectionScreen.ClearRequests();
                Exit();
            }
            else if (_disconnectionScreen.WasSessionRefused)
            {
                _disconnectionScreen.ClearRequests();
                EndGameSession(_disconnectionScreen.RefusalNoticeKey);
            }
            else if (_disconnectionScreen.HasMatchEndedWhileAway)
            {
                _disconnectionScreen.ClearRequests();
                ShowRoomWithNotice(TextKeys.Room.MatchEndedWhileAwayNotice);
            }
            else if (_disconnectionScreen.IsMatchAwaitingPlayers)
            {
                _disconnectionScreen.ClearRequests();
                ShowScreen(ScreenId.Resume);
            }
        }

        private void FollowConnectionLostRequests()
        {
            if (_connectionLostScreen is null)
            {
                return;
            }

            if (_connectionLostScreen.WasLogInRequested)
            {
                _connectionLostScreen.ClearRequests();
                LeaveEndedSession();
            }
            else if (_connectionLostScreen.WasSessionRefused)
            {
                _connectionLostScreen.ClearRequests();
                EndGameSession(_connectionLostScreen.RefusalNoticeKey);
            }
            else if (_connectionLostScreen.IsMatchAwaitingPlayers)
            {
                _connectionLostScreen.ClearRequests();
                ShowScreen(ScreenId.Resume);
            }
            else if (_connectionLostScreen.IsResumed)
            {
                _connectionLostScreen.ClearRequests();
                ShowScreen(FindScreenAfterReconnection());
            }
        }

        private ScreenId FindScreenAfterReconnection()
        {
            ScreenId nextScreen = _playerSession.CurrentRoom is null ? ScreenId.MainMenu : ScreenId.Room;

            return nextScreen;
        }

        private void FollowResumeRequests()
        {
            if ((_resumeScreen is not null) && _resumeScreen.WasMatchLost)
            {
                _resumeScreen.ClearRequests();
                _playerSession.LeaveMatch();
                ShowRoomWithNotice(TextKeys.Room.MatchEndedWhileAwayNotice);
            }
        }

        private void ShowScreen(ScreenId screenId)
        {
            _screensById[_openScreen].Close();
            _openScreen = screenId;
            Screen selectedScreen = _screensById[screenId];

            _screenContainer?.Widgets.Clear();
            _screenContainer?.Widgets.Add(selectedScreen.Root);
            selectedScreen.Open();
            LanguageRefresher.Refresh(selectedScreen.Root);
            ApplyScreenLook(selectedScreen.UsesMenuLook);
            FollowMenuHeader(selectedScreen);
        }

        private void ApplyScreenLook(bool usesMenuLook)
        {
            if (_plankBackdrop is not null)
            {
                _plankBackdrop.Visible = usesMenuLook;
            }

            if (_layoutRoot is not null)
            {
                _layoutRoot.Padding = usesMenuLook ? Metrics.ScreenPadding : Metrics.NoPadding;
            }
        }

        private void FollowMenuHeader(Screen selectedScreen)
        {
            if (_menuHeaderView is null)
            {
                return;
            }

            _menuHeaderView.FollowScreen(selectedScreen.ShowsHeader && selectedScreen.UsesMenuLook, selectedScreen.HeaderKey, selectedScreen.HeaderArguments);
            _menuHeaderView.FollowAccount(_playerSession.IsLoggedIn, _playerSession.IsGuest);
            _menuHeaderView.ShowAccount(selectedScreen.ShowsAccount);
            _menuHeaderView.ShowActions(selectedScreen.HeaderActions);
            _menuHeaderView.ShowLead(selectedScreen.HeaderLead);
            LanguageRefresher.Refresh(_menuHeaderView.Root);
        }
    }
}

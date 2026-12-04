using Microsoft.Xna.Framework;

using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class StartupScreen : Screen
    {
        private const double ReadyDisplaySeconds = 0.8;
        private const int StatusSpacing = 14;

        private readonly StartupFlow _startupFlow;

        private LocalizedLabel? _statusLabel;
        private VerticalStackPanel? _failureNotice;
        private LocalizedLabel? _failureDetail;
        private double _readyElapsedSeconds;

        internal StartupScreen(StartupFlow startupFlow)
            : base(TextKeys.Startup.ConnectingStatus, false)
        {
            _startupFlow = startupFlow;
        }

        internal override bool UsesMenuLook => true;

        internal bool WasExitRequested { get; private set; }

        internal override void Update(GameTime gameTime)
        {
            ServerCheckState checkState = _startupFlow.FollowCheck();
            if (checkState == ServerCheckState.Checking)
            {
                return;
            }

            ShowCheckState(checkState, gameTime);
        }

        protected override Widget Build()
        {
            _statusLabel = new LocalizedLabel(TextKeys.Startup.ConnectingStatus)
            {
                Font = Fonts.Body,
                TextColor = Theme.BoardSoftInk,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, StatusSpacing, 0, 0),
            };
            _failureNotice = BuildFailureNotice();

            var startupLayout = new VerticalStackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            startupLayout.Widgets.Add(LabelFactory.CreateGameName());
            startupLayout.Widgets.Add(_statusLabel);
            startupLayout.Widgets.Add(_failureNotice);

            var menuFrame = new MenuFrame(startupLayout, true);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private VerticalStackPanel BuildFailureNotice()
        {
            VerticalStackPanel failureMessage = PanelFactory.CreateFailureBox(TextKeys.Common.ServerErrorTitle);
            LocalizedLabel failureDetail = LabelFactory.CreateParagraph(TextKeys.Common.ServerErrorDetail);
            failureMessage.Widgets.Add(failureDetail);
            _failureDetail = failureDetail;

            LocalizedButton retryButton = ButtonFactory.CreatePrimaryButton(TextKeys.Common.RetryButton);
            LocalizedButton exitButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.ExitButton);
            retryButton.Click += RetryButtonOnClick;
            exitButton.Click += ExitButtonOnClick;
            HorizontalStackPanel failureActions = PanelFactory.CreateButtonRow();
            failureActions.HorizontalAlignment = HorizontalAlignment.Center;
            failureActions.Widgets.Add(retryButton);
            failureActions.Widgets.Add(exitButton);

            var failureNotice = new VerticalStackPanel
            {
                Width = Metrics.NoticeWidth,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = Metrics.FieldSpacing,
                Margin = new Thickness(0, StatusSpacing, 0, 0),
                Visible = false,
            };
            failureNotice.Widgets.Add(failureMessage);
            failureNotice.Widgets.Add(failureActions);

            return failureNotice;
        }

        private void ShowCheckState(ServerCheckState checkState, GameTime gameTime)
        {
            if ((_statusLabel is null) || (_failureNotice is null) || (_failureDetail is null))
            {
                return;
            }

            if (checkState == ServerCheckState.Ready)
            {
                ShowReady(_statusLabel, gameTime);
            }
            else
            {
                _failureDetail.TextKey = checkState == ServerCheckState.UntrustedServer ? TextKeys.Startup.UntrustedServer : TextKeys.Common.ServerErrorDetail;
                _statusLabel.Visible = false;
                _failureNotice.Visible = true;
            }
        }

        private void ShowReady(LocalizedLabel statusLabel, GameTime gameTime)
        {
            statusLabel.TextKey = TextKeys.Startup.ReadyStatus;
            _readyElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (_readyElapsedSeconds >= ReadyDisplaySeconds)
            {
                RequestedScreen = ScreenId.MainMenu;
            }
        }

        private void RetryButtonOnClick(object sender, MyraEventArgs e)
        {
            _startupFlow.Retry();
            if ((_statusLabel is null) || (_failureNotice is null))
            {
                return;
            }

            _failureNotice.Visible = false;
            _statusLabel.Visible = true;
            _statusLabel.TextKey = TextKeys.Startup.ConnectingStatus;
        }

        private void ExitButtonOnClick(object sender, MyraEventArgs e)
        {
            WasExitRequested = true;
        }
    }
}

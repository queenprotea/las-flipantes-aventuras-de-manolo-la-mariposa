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
    internal sealed class ConnectionLostScreen : Screen
    {
        private const int StatusSpacing = 14;

        private readonly DisconnectionFlow _disconnectionFlow;
        private readonly NoticeBox _noticeBox = new NoticeBox();
        private readonly LocalizedButton _retryButton = ButtonFactory.CreatePrimaryButton(TextKeys.Common.RetryButton);

        internal ConnectionLostScreen(DisconnectionFlow disconnectionFlow)
            : base(TextKeys.ConnectionLost.HeaderLabel, false)
        {
            _disconnectionFlow = disconnectionFlow;
            _retryButton.Click += RetryButtonOnClick;
        }

        internal override bool UsesMenuLook => true;

        internal bool WasLogInRequested { get; private set; }

        internal bool WasSessionRefused { get; private set; }

        internal string RefusalNoticeKey => _disconnectionFlow.RefusalNoticeKey;

        internal bool IsResumed { get; private set; }

        internal bool IsMatchAwaitingPlayers { get; private set; }

        internal override void Open()
        {
            _noticeBox.Hide();
            ClearRequests();
            _disconnectionFlow.Open();
            _retryButton.Enabled = _disconnectionFlow.CanRetry;
        }

        internal override void Update(GameTime gameTime)
        {
            _disconnectionFlow.Advance(gameTime.ElapsedGameTime);
            DisconnectionOutcome? outcome = _disconnectionFlow.TakeOutcome();
            if (outcome is not null)
            {
                ShowOutcome(outcome);
            }

            _retryButton.Enabled = _disconnectionFlow.CanRetry;
        }

        internal void ClearRequests()
        {
            WasLogInRequested = false;
            WasSessionRefused = false;
            IsResumed = false;
            IsMatchAwaitingPlayers = false;
        }

        protected override Widget Build()
        {
            var statusLabel = new LocalizedLabel(TextKeys.ConnectionLost.ReconnectingStatus)
            {
                Font = Fonts.Body,
                TextColor = Theme.BoardSoftInk,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, StatusSpacing, 0, 0),
            };
            _noticeBox.HorizontalAlignment = HorizontalAlignment.Center;

            var connectionLostLayout = new VerticalStackPanel
            {
                Width = Metrics.NoticeWidth,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = Metrics.FieldSpacing,
            };
            connectionLostLayout.Widgets.Add(LabelFactory.CreateGameName());
            connectionLostLayout.Widgets.Add(LabelFactory.CreateCenteredTitle(TextKeys.Disconnection.ConnectionLostTitle, Fonts.Notice));
            connectionLostLayout.Widgets.Add(statusLabel);
            connectionLostLayout.Widgets.Add(_noticeBox);
            connectionLostLayout.Widgets.Add(BuildActions());

            var menuFrame = new MenuFrame(connectionLostLayout, true);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private HorizontalStackPanel BuildActions()
        {
            LocalizedButton logInButton = ButtonFactory.CreateSecondaryButton(TextKeys.ConnectionLost.BackToLogInButton);
            logInButton.Click += LogInButtonOnClick;
            HorizontalStackPanel actionButtons = PanelFactory.CreateButtonRow();
            actionButtons.HorizontalAlignment = HorizontalAlignment.Center;
            actionButtons.Widgets.Add(_retryButton);
            actionButtons.Widgets.Add(logInButton);

            return actionButtons;
        }

        private void ShowOutcome(DisconnectionOutcome outcome)
        {
            if (outcome.Notice is Notice notice)
            {
                DisplayNotice(_noticeBox, notice);
            }

            if (outcome.IsResumed)
            {
                _noticeBox.Hide();
            }

            WasSessionRefused |= outcome.IsSessionRefused;
            IsResumed |= outcome.IsResumed;
            IsMatchAwaitingPlayers |= outcome.IsMatchAwaitingPlayers;
        }

        private void RetryButtonOnClick(object sender, MyraEventArgs e)
        {
            _disconnectionFlow.Retry();
        }

        private void LogInButtonOnClick(object sender, MyraEventArgs e)
        {
            WasLogInRequested = true;
        }
    }
}

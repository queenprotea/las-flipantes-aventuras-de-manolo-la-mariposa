using Microsoft.Xna.Framework;

using Myra.Events;
using Myra.Graphics2D.UI;

using Torres.Client.Contracts;
using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class GuestAccessScreen : Screen
    {
        private readonly GuestAccessFlow _guestAccessFlow;
        private readonly LabeledTextBox _aliasField = new LabeledTextBox(TextKeys.GuestAccess.MatchNameLabel, false, AccountLimits.LongestGuestAlias);
        private readonly LocalizedLabel _aliasErrorLabel;
        private readonly LocalizedButton _enterButton;

        internal GuestAccessScreen(GuestAccessFlow guestAccessFlow)
            : base(TextKeys.GuestAccess.HeaderLabel, true)
        {
            _guestAccessFlow = guestAccessFlow;
            _aliasErrorLabel = LabelFactory.CreateErrorMessage(TextKeys.Common.RequiredField);
            _enterButton = ButtonFactory.CreatePrimaryButton(TextKeys.GuestAccess.EnterButton);
        }

        internal override bool UsesMenuLook => true;

        internal override bool ShowsAccount => false;

        internal bool WasServerUnreachable { get; private set; }

        internal override void Open()
        {
            _aliasErrorLabel.Visible = false;
        }

        internal override void Update(GameTime gameTime)
        {
            GuestAccessOutcome? outcome = _guestAccessFlow.TakeOutcome();
            if (outcome is not null)
            {
                Show(outcome);
            }

            _enterButton.Enabled = !_guestAccessFlow.IsWaiting;
        }

        internal void ClearRequests()
        {
            WasServerUnreachable = false;
        }

        protected override Widget Build()
        {
            var menuFrame = new MenuFrame(BuildCard(), true);
            LocalizedButton backButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.BackButton);
            backButton.Click += BackButtonOnClick;
            menuFrame.AddHeaderButton(backButton);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private VerticalStackPanel BuildCard()
        {
            VerticalStackPanel card = PanelFactory.CreateCard(Sizes.GuestCardWidth);
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;

            var nameField = new VerticalStackPanel { Spacing = Metrics.FieldLabelSpacing };
            nameField.Widgets.Add(_aliasField);
            nameField.Widgets.Add(_aliasErrorLabel);
            card.Widgets.Add(nameField);

            card.Widgets.Add(LabelFactory.CreateParagraph(TextKeys.GuestAccess.Limitations));

            _enterButton.HorizontalAlignment = HorizontalAlignment.Stretch;
            _enterButton.LabelAlignment = HorizontalAlignment.Center;
            _enterButton.Click += EnterButtonOnClick;
            card.Widgets.Add(_enterButton);

            return card;
        }

        private void EnterButtonOnClick(object sender, MyraEventArgs e)
        {
            _aliasErrorLabel.Visible = false;
            string? errorKey = _guestAccessFlow.StartGuestAccess(_aliasField.Value);
            if (errorKey is not null)
            {
                ShowError(errorKey);
            }
        }

        private void Show(GuestAccessOutcome outcome)
        {
            if (outcome.IsServerUnreachable)
            {
                WasServerUnreachable = true;
            }
            else if (outcome.ErrorKey is string errorKey)
            {
                ShowError(errorKey);
            }
            else if (outcome.NextScreen is ScreenId nextScreen)
            {
                _aliasField.Box.Text = string.Empty;
                RequestedScreen = nextScreen;
            }
        }

        private void ShowError(string textKey)
        {
            _aliasErrorLabel.TextKey = textKey;
            _aliasErrorLabel.Visible = true;
        }

        private void BackButtonOnClick(object sender, MyraEventArgs e)
        {
            RequestedScreen = GuestAccessFlow.FindScreenToCancel();
        }
    }
}

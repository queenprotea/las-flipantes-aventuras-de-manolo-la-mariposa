using Microsoft.Xna.Framework;

using Myra.Graphics2D.UI;

using Torres.Client.Contracts;
using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class LoginScreen : Screen
    {
        private readonly LoginFlow _loginFlow;
        private readonly LabeledTextBox _usernameField = new LabeledTextBox(TextKeys.Login.UsernameLabel, false, AccountLimits.LongestUsername);
        private readonly LabeledTextBox _passwordField = new LabeledTextBox(TextKeys.Login.PasswordLabel, true, AccountLimits.LongestPassword);
        private readonly LocalizedLabel _errorLabel = LabelFactory.CreateErrorMessage(TextKeys.Login.InvalidCredentials);
        private readonly LocalizedLabel _confirmationLabel = LabelFactory.CreateSuccessMessage(TextKeys.Login.PasswordChanged);
        private readonly NoticeBox _banNotice = new NoticeBox();
        private readonly LocalizedButton _logInButton = ButtonFactory.CreatePrimaryButton(TextKeys.Login.LogInButton);
        private readonly LocalizedButton _guestButton;
        private readonly LocalizedButton _backToMenuButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.BackToMenuButton);
        private readonly LocalizedButton _backToProfileButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.BackButton);

        internal LoginScreen(LoginFlow loginFlow)
            : base(TextKeys.Login.HeaderLabel, true)
        {
            _loginFlow = loginFlow;
            _guestButton = ButtonFactory.CreateSecondaryButton(TextKeys.Login.PlayAsGuestLink);
            _confirmationLabel.Visible = false;
        }

        internal override bool UsesMenuLook => true;

        internal override bool ShowsAccount => false;

        internal override void Open()
        {
            _guestButton.Visible = _loginFlow.CanEnterAsGuest;
            bool isGuest = _loginFlow.IsGuest;
            _backToMenuButton.Visible = !isGuest;
            _backToProfileButton.Visible = isGuest;
        }

        internal override void Update(GameTime gameTime)
        {
            LoginOutcome? outcome = _loginFlow.TakeOutcome();
            if (outcome is not null)
            {
                Show(outcome);
            }

            _logInButton.Enabled = !_loginFlow.IsWaiting;
        }

        internal void ShowNotice(string textKey)
        {
            ShowError(textKey);
        }

        internal void ShowConfirmation(string textKey)
        {
            _errorLabel.Visible = false;
            _confirmationLabel.TextKey = textKey;
            _confirmationLabel.Visible = true;
        }

        protected override Widget Build()
        {
            var menuFrame = new MenuFrame(BuildCard(), true);
            _backToMenuButton.Click += BackToMenuButtonOnClick;
            _backToProfileButton.Click += BackToProfileButtonOnClick;
            menuFrame.AddHeaderButton(_backToMenuButton);
            menuFrame.AddHeaderButton(_backToProfileButton);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private VerticalStackPanel BuildCard()
        {
            VerticalStackPanel card = PanelFactory.CreateCard(Sizes.LoginCardWidth);
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;
            card.Widgets.Add(_banNotice);
            card.Widgets.Add(_confirmationLabel);
            card.Widgets.Add(_usernameField);

            var passwordField = new VerticalStackPanel { Spacing = Metrics.FieldLabelSpacing };
            passwordField.Widgets.Add(_passwordField);
            passwordField.Widgets.Add(_errorLabel);
            card.Widgets.Add(passwordField);

            LocalizedButton forgotAccessButton = ButtonFactory.CreateLinkButton(TextKeys.Login.ForgotAccessLink);
            forgotAccessButton.HorizontalAlignment = HorizontalAlignment.Right;
            forgotAccessButton.Click += ForgotAccessButtonOnClick;
            card.Widgets.Add(forgotAccessButton);

            _logInButton.HorizontalAlignment = HorizontalAlignment.Stretch;
            _logInButton.LabelAlignment = HorizontalAlignment.Center;
            _logInButton.Click += LogInButtonOnClick;
            card.Widgets.Add(_logInButton);
            card.Widgets.Add(PanelFactory.CreateDivider());

            LocalizedButton createAccountButton = ButtonFactory.CreateSecondaryButton(TextKeys.Login.CreateAccountButton);
            createAccountButton.Click += CreateAccountButtonOnClick;
            _guestButton.Click += GuestButtonOnClick;
            card.Widgets.Add(PanelFactory.CreateSharedButtonRow(createAccountButton, _guestButton, Sizes.LoginCardWidth));

            return card;
        }

        private void Show(LoginOutcome outcome)
        {
            if (outcome.IsBanned)
            {
                _banNotice.ShowMessage(TextKeys.Login.AccountBannedTitle, TextKeys.Login.AccountBannedDetail, null);
            }
            else if (outcome.ErrorKey is string errorKey)
            {
                ShowError(errorKey);
            }
            else if (outcome.NextScreen is ScreenId nextScreen)
            {
                _passwordField.Box.Text = string.Empty;
                RequestedScreen = nextScreen;
            }
        }

        private void ShowError(string textKey)
        {
            _confirmationLabel.Visible = false;
            _errorLabel.TextKey = textKey;
            _errorLabel.Visible = true;
        }

        private void LogInButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            _errorLabel.Visible = false;
            _confirmationLabel.Visible = false;
            _banNotice.Hide();
            string? errorKey = _loginFlow.StartLogin(_usernameField.Value, _passwordField.Value);
            if (errorKey is not null)
            {
                ShowError(errorKey);
            }
        }

        private void CreateAccountButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = LoginFlow.FindScreenToCreateAccount();
        }

        private void ForgotAccessButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = LoginFlow.FindScreenToRecoverAccess();
        }

        private void GuestButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = LoginFlow.FindScreenToPlayAsGuest();
        }

        private void BackToMenuButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = _loginFlow.FindScreenToGoBack();
        }

        private void BackToProfileButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = _loginFlow.FindScreenToGoBack();
        }
    }
}

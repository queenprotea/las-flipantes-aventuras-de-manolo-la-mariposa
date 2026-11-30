using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Avatars;
using Torres.Client.Localization;
using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal sealed class MenuHeaderView
    {
        private readonly LocalizedLabel _headerLabel = new LocalizedLabel(TextKeys.Common.GameName);
        private readonly Label _usernameLabel = new Label { SupportsCommands = false };
        private readonly LocalizedLabel _roleLabel = new LocalizedLabel(TextKeys.Common.RegisteredRole);
        private readonly Label _connectionDot = new Label();
        private readonly LocalizedLabel _connectionLabel = new LocalizedLabel(TextKeys.Common.OfflineStatus);
        private readonly HorizontalStackPanel _actionSlot = new HorizontalStackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };

        private readonly HorizontalStackPanel _leadSlot = new HorizontalStackPanel { VerticalAlignment = VerticalAlignment.Center };
        private readonly HorizontalStackPanel _accountArea = new HorizontalStackPanel { VerticalAlignment = VerticalAlignment.Center };
        private readonly AvatarView _avatarView;
        private readonly LocalizedButton _logInButton;
        private readonly Button _accountButton;
        private readonly Panel _titleCard;

        internal MenuHeaderView(AvatarCache avatarCache)
        {
            _avatarView = new AvatarView(avatarCache, MenuLayout.AccountAvatarSize);
            _logInButton = BuildLogInButton();
            _accountButton = BuildAccountButton();
            _titleCard = BuildTitleCard();

            _accountArea.Widgets.Add(_logInButton);
            _accountArea.Widgets.Add(_accountButton);

            var identityRow = new HorizontalStackPanel
            {
                Spacing = MenuLayout.HeaderSpacing,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
            };
            identityRow.Widgets.Add(_accountArea);
            identityRow.Widgets.Add(_leadSlot);
            identityRow.Widgets.Add(_titleCard);

            var headerRow = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 0, 0, MenuLayout.HeaderBottomSpacing),
                Visible = false,
            };
            headerRow.Widgets.Add(identityRow);
            headerRow.Widgets.Add(_actionSlot);
            Root = headerRow;
            FollowAccount(false, false);
        }

        internal Widget Root { get; }

        internal bool WasLogInRequested { get; private set; }

        internal bool WasProfileRequested { get; private set; }

        internal void FollowScreen(bool showsHeader, string headerKey, string[]? headerArguments)
        {
            Root.Visible = showsHeader;
            if (showsHeader)
            {
                _headerLabel.TextArguments = headerArguments;
                _headerLabel.TextKey = headerKey;
            }
        }

        internal void FollowAccount(bool isLoggedIn, bool isGuest)
        {
            _logInButton.Visible = !isLoggedIn;
            _accountButton.Visible = isLoggedIn;
            _roleLabel.TextKey = isGuest ? TextKeys.Common.GuestRole : TextKeys.Common.RegisteredRole;
            _connectionDot.TextColor = isLoggedIn ? Theme.MintLine : Theme.Blush;
            _connectionLabel.TextKey = isLoggedIn ? TextKeys.Common.ConnectedStatus : TextKeys.Common.OfflineStatus;
        }

        internal void ShowAccount(bool showsAccount)
        {
            _accountArea.Visible = showsAccount;
        }

        internal void ShowActions(Widget? headerActions)
        {
            _actionSlot.Widgets.Clear();
            if (headerActions is not null)
            {
                _actionSlot.Widgets.Add(headerActions);
            }
        }

        internal void ShowLead(Widget? headerLead)
        {
            _leadSlot.Widgets.Clear();
            _titleCard.Visible = headerLead is null;
            if (headerLead is not null)
            {
                _leadSlot.Widgets.Add(headerLead);
            }
        }

        internal void Update(string displayName, string? avatarReference)
        {
            _usernameLabel.Text = displayName;
            _avatarView.AvatarReference = avatarReference;
            _avatarView.Refresh();
        }

        internal void ClearRequests()
        {
            WasLogInRequested = false;
            WasProfileRequested = false;
        }

        private LocalizedButton BuildLogInButton()
        {
            LocalizedButton logInButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.LogInButton);
            MenuButtonLook.ApplyBackPillSize(logInButton);
            logInButton.HorizontalAlignment = HorizontalAlignment.Left;
            logInButton.Click += LogInButtonOnClick;

            return logInButton;
        }

        private Button BuildAccountButton()
        {
            _usernameLabel.Font = Fonts.Control;
            _usernameLabel.TextColor = Theme.Ink;
            var accountNames = new VerticalStackPanel
            {
                Spacing = MenuLayout.AccountNameSpacing,
                VerticalAlignment = VerticalAlignment.Center,
            };
            accountNames.Widgets.Add(_usernameLabel);
            accountNames.Widgets.Add(BuildAccountStatus());

            var accountContent = new HorizontalStackPanel
            {
                Spacing = Metrics.ButtonSpacing,
                VerticalAlignment = VerticalAlignment.Center,
            };
            accountContent.Widgets.Add(_avatarView.Root);
            accountContent.Widgets.Add(accountNames);

            VolumeTextures volumeTextures = MenuLook.GetTextures();
            var accountButton = new Button
            {
                Content = accountContent,
                Padding = MenuLayout.AccountChipPadding,
                Background = volumeTextures.ActivePillBrush,
                OverBackground = volumeTextures.HoveredPillBrush,
                PressedBackground = volumeTextures.HoveredPillBrush,
                VerticalAlignment = VerticalAlignment.Center,
            };
            accountButton.Click += AccountButtonOnClick;

            return accountButton;
        }

        private HorizontalStackPanel BuildAccountStatus()
        {
            _roleLabel.Font = Fonts.Label;
            _roleLabel.TextColor = Theme.SoftInk;
            var statusSeparator = new Label
            {
                Text = DisplaySymbols.InlineSeparator,
                Font = Fonts.Label,
                TextColor = Theme.SoftInk,
            };
            _connectionDot.Text = DisplaySymbols.ConnectionDot;
            _connectionDot.Font = Fonts.Label;
            _connectionLabel.Font = Fonts.Label;
            _connectionLabel.TextColor = Theme.SoftInk;

            var accountStatus = new HorizontalStackPanel { Spacing = MenuLayout.AccountStatusSpacing };
            accountStatus.Widgets.Add(_roleLabel);
            accountStatus.Widgets.Add(statusSeparator);
            accountStatus.Widgets.Add(_connectionDot);
            accountStatus.Widgets.Add(_connectionLabel);

            return accountStatus;
        }

        private Panel BuildTitleCard()
        {
            _headerLabel.Font = Fonts.Heading;
            _headerLabel.TextColor = Theme.Ink;
            _headerLabel.VerticalAlignment = VerticalAlignment.Center;

            var titleCard = new Panel
            {
                Padding = MenuLayout.TitleCardPadding,
                Background = MenuLook.GetTextures().CardBrush,
                VerticalAlignment = VerticalAlignment.Center,
            };
            titleCard.Widgets.Add(_headerLabel);

            return titleCard;
        }

        private void LogInButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            WasLogInRequested = true;
        }

        private void AccountButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            WasProfileRequested = true;
        }
    }
}

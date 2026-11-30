using FontStashSharp.RichText;

using Microsoft.Xna.Framework;

using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class MainMenuScreen : Screen
    {
        private const int MostInvitationsCounted = 9;

        private readonly LanguagePreference _languagePreference;
        private readonly MainMenuFlow _mainMenuFlow;
        private LocalizedButton? _exitButton;
        private LocalizedButton? _languageButton;
        private Button? _roomsButton;
        private Button? _rankingButton;
        private Button? _friendsButton;
        private Button? _invitationsButton;
        private Button? _historyButton;
        private Label? _invitationsMark;
        private NoticeBox? _noticeBox;
        private int? _shownInvitationsRevision;

        internal MainMenuScreen(LanguagePreference languagePreference, MainMenuFlow mainMenuFlow)
            : base(TextKeys.Common.GameName, true)
        {
            _languagePreference = languagePreference;
            _mainMenuFlow = mainMenuFlow;
        }

        internal override bool UsesMenuLook => true;

        internal bool WasExitRequested { get; private set; }

        internal override void Open()
        {
            _noticeBox?.Hide();
            FollowSession();
            ShowInvitationCount();
            _mainMenuFlow.Open();
        }

        internal override void Update(GameTime gameTime)
        {
            _mainMenuFlow.Follow();
            if (_shownInvitationsRevision != _mainMenuFlow.InvitationsRevision)
            {
                ShowInvitationCount();
            }
        }

        internal void ShowNotice(string titleKey, string bodyKey, string[]? bodyArguments)
        {
            _noticeBox?.ShowMessage(titleKey, bodyKey, bodyArguments);
        }

        internal void ShowTitleNotice(string titleKey)
        {
            _noticeBox?.ShowTitle(titleKey);
        }

        internal void FollowLanguage()
        {
            if (_languageButton is null)
            {
                return;
            }

            _languageButton.TextArgumentKey = _languagePreference.CurrentLanguage.NameKey;
            _languageButton.RefreshText();
        }

        protected override Widget Build()
        {
            var menuContent = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            Panel ambiencePanel = PanelFactory.CreateAmbiencePanel();
            ambiencePanel.Margin = MenuLayout.AmbienceMargin;
            menuContent.Widgets.Add(ambiencePanel);
            menuContent.Widgets.Add(BuildCardRow());

            _noticeBox = new NoticeBox
            {
                Width = Metrics.NoticeWidth,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
            };
            menuContent.Widgets.Add(_noticeBox);

            var menuFrame = new MenuFrame(menuContent, false);
            menuFrame.AddSideAction(BuildLanguageButton());
            _exitButton = ButtonFactory.CreateDestructiveButton(TextKeys.MainMenu.ExitButton);
            _exitButton.Click += ExitButtonOnClick;
            menuFrame.AddSideAction(_exitButton);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private static Panel CreateMenuCardContent(MenuCardLook cardLook)
        {
            Color inkColor = cardLook.IsFeatured ? Theme.MintInk : Theme.Ink;
            var cardSymbol = new Label
            {
                Text = cardLook.Symbol,
                Font = Fonts.Heading,
                TextColor = inkColor,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var symbolCircle = new Panel
            {
                Width = MenuLayout.MenuCardIconSize,
                Height = MenuLayout.MenuCardIconSize,
                Background = MenuLook.GetTextures().MenuIconBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            symbolCircle.Widgets.Add(cardSymbol);

            var cardLabel = new LocalizedLabel(cardLook.TextKey)
            {
                Font = Fonts.Body,
                TextColor = inkColor,
                HorizontalAlignment = HorizontalAlignment.Center,
            };

            var cardCenter = new VerticalStackPanel
            {
                Spacing = MenuLayout.MenuCardContentSpacing,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            cardCenter.Widgets.Add(symbolCircle);
            cardCenter.Widgets.Add(cardLabel);

            var cardStripe = new Panel
            {
                Height = MenuLayout.MenuCardStripeHeight,
                Background = cardLook.StripeBrush,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Bottom,
            };

            var cardContent = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            cardContent.Widgets.Add(cardCenter);
            cardContent.Widgets.Add(cardStripe);

            return cardContent;
        }

        private static Button CreateMenuCard(MenuCardLook cardLook, Widget? cornerBadge)
        {
            Panel cardContent = CreateMenuCardContent(cardLook);
            if (cornerBadge is not null)
            {
                cardContent.Widgets.Add(cornerBadge);
            }

            VolumeTextures volumeTextures = MenuLook.GetTextures();
            IBrush restingBrush = cardLook.IsFeatured ? volumeTextures.FeaturedCardBrush : volumeTextures.CardBrush;
            IBrush hoveredBrush = cardLook.IsFeatured ? volumeTextures.FeaturedCardBrush : volumeTextures.HoveredPillBrush;
            var menuCard = new Button
            {
                Content = cardContent,
                Width = MenuLayout.MenuCardWidth,
                Height = MenuLayout.MenuCardHeight,
                Padding = MenuLayout.MenuCardPadding,
                Background = restingBrush,
                OverBackground = hoveredBrush,
                PressedBackground = hoveredBrush,
                DisabledBackground = volumeTextures.CardBrush,
                VerticalAlignment = VerticalAlignment.Bottom,
            };

            return menuCard;
        }

        private static void ApplyAvailability(Button? menuCard, bool isAvailable)
        {
            if (menuCard is null)
            {
                return;
            }

            menuCard.Enabled = isAvailable;
            menuCard.Opacity = isAvailable ? MenuLayout.AvailableCardOpacity : MenuLayout.UnavailableCardOpacity;
        }

        private static string FormatInvitationCount(int invitationCount)
        {
            string countText = DisplayFormats.FormatInteger(invitationCount);
            if (invitationCount > MostInvitationsCounted)
            {
                countText = DisplaySymbols.CountOverflow;
            }

            return countText;
        }

        private void ShowInvitationCount()
        {
            _shownInvitationsRevision = _mainMenuFlow.InvitationsRevision;
            if (_invitationsMark is null)
            {
                return;
            }

            int invitationCount = _mainMenuFlow.CountInvitations();
            _invitationsMark.Text = FormatInvitationCount(invitationCount);
            _invitationsMark.Visible = invitationCount > 0;
        }

        private void FollowSession()
        {
            bool canUseAccountFeatures = _mainMenuFlow.CanUseAccountFeatures;
            ApplyAvailability(_invitationsButton, canUseAccountFeatures);
            ApplyAvailability(_friendsButton, canUseAccountFeatures);
            ApplyAvailability(_historyButton, canUseAccountFeatures);
        }

        private HorizontalStackPanel BuildCardRow()
        {
            var cardRow = new HorizontalStackPanel
            {
                Spacing = MenuLayout.MenuCardSpacing,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
            };

            _roomsButton = CreateMenuCard(new MenuCardLook(TextKeys.MainMenu.RoomsButton, DisplaySymbols.RoomsMark, Theme.ChosenActionLineBrush, true), null);
            _roomsButton.Click += RoomsButtonOnClick;
            cardRow.Widgets.Add(_roomsButton);
            _invitationsButton = CreateMenuCard(new MenuCardLook(TextKeys.MainMenu.InvitationsButton, DisplaySymbols.InvitationsMark, Theme.LavenderLineBrush, false), BuildInvitationsMark());
            _invitationsButton.Click += InvitationsButtonOnClick;
            cardRow.Widgets.Add(_invitationsButton);
            _friendsButton = CreateMenuCard(new MenuCardLook(TextKeys.MainMenu.FriendsButton, DisplaySymbols.FriendsMark, Theme.BlushBrush, false), null);
            _friendsButton.Click += FriendsButtonOnClick;
            cardRow.Widgets.Add(_friendsButton);
            _historyButton = CreateMenuCard(new MenuCardLook(TextKeys.MainMenu.HistoryButton, DisplaySymbols.HistoryMark, Theme.ButterLineBrush, false), null);
            _historyButton.Click += HistoryButtonOnClick;
            cardRow.Widgets.Add(_historyButton);
            _rankingButton = CreateMenuCard(new MenuCardLook(TextKeys.MainMenu.RankingButton, DisplaySymbols.RankingMark, Theme.MintLineBrush, false), null);
            _rankingButton.Click += RankingButtonOnClick;
            cardRow.Widgets.Add(_rankingButton);

            return cardRow;
        }

        private Label BuildInvitationsMark()
        {
            var invitationsMark = new Label
            {
                Width = MenuLayout.MenuCardBadgeSize,
                Height = MenuLayout.MenuCardBadgeSize,
                Font = Fonts.Small,
                TextColor = Theme.BlushInk,
                Background = MenuLook.GetTextures().MenuBadgeBrush,
                TextAlign = TextHorizontalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Visible = false,
            };
            _invitationsMark = invitationsMark;

            return invitationsMark;
        }

        private LocalizedButton BuildLanguageButton()
        {
            _languageButton = ButtonFactory.CreateSecondaryButton(TextKeys.MainMenu.LanguageButton);
            _languageButton.TextArgumentKey = _languagePreference.CurrentLanguage.NameKey;
            _languageButton.RefreshText();
            _languageButton.Click += LanguageButtonOnClick;

            return _languageButton;
        }

        private void RankingButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.GlobalRanking;
        }

        private void ExitButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            WasExitRequested = true;
        }

        private void RoomsButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.Rooms;
        }

        private void LanguageButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.Language;
        }

        private void FriendsButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.Friends;
        }

        private void InvitationsButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.Invitations;
        }

        private void HistoryButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.History;
        }
    }
}

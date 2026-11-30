using Microsoft.Xna.Framework;

using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class LanguageScreen : Screen
    {
        private readonly LanguagePreference _languagePreference;
        private readonly LocalizedButton _spanishOption = CreateLanguageOptionButton(LanguagePreference.Spanish.NameKey);
        private readonly LocalizedButton _englishOption = CreateLanguageOptionButton(LanguagePreference.English.NameKey);
        private readonly Label _spanishMark;
        private readonly Label _englishMark;
        private readonly LocalizedLabel _saveErrorMessage = LabelFactory.CreateErrorMessage(TextKeys.Language.SaveError);

        internal LanguageScreen(LanguagePreference languagePreference)
            : base(TextKeys.Language.HeaderLabel, true)
        {
            _languagePreference = languagePreference;
            _spanishMark = _spanishOption.SetTrailingMark(DisplaySymbols.CheckMark, Theme.MintInk);
            _englishMark = _englishOption.SetTrailingMark(DisplaySymbols.CheckMark, Theme.MintInk);
        }

        internal override bool UsesMenuLook => true;

        internal override void Update(GameTime gameTime)
        {
            _saveErrorMessage.Visible = _languagePreference.HasSaveFailed;
        }

        protected override Widget Build()
        {
            VerticalStackPanel card = PanelFactory.CreateCard(Sizes.LanguageCardWidth);
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;

            _spanishOption.Click += SpanishOptionOnClick;
            _englishOption.Click += EnglishOptionOnClick;

            var languageOptions = new VerticalStackPanel { Spacing = Metrics.ListSpacing };
            languageOptions.Widgets.Add(_spanishOption);
            languageOptions.Widgets.Add(_englishOption);
            card.Widgets.Add(languageOptions);
            card.Widgets.Add(_saveErrorMessage);

            UpdateSelectionMarks();

            var menuFrame = new MenuFrame(card, true);
            LocalizedButton backButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.BackButton);
            backButton.Click += BackButtonOnClick;
            menuFrame.AddHeaderButton(backButton);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private static LocalizedButton CreateLanguageOptionButton(string textKey)
        {
            VolumeTextures volumeTextures = MenuLook.GetTextures();
            var languageOptionButton = new LocalizedButton(textKey)
            {
                LabelColor = Theme.Ink,
                LabelFont = Fonts.Body,
                Padding = MenuLayout.SidePillPadding,
                Background = volumeTextures.PillBrush,
                OverBackground = volumeTextures.HoveredPillBrush,
                PressedBackground = volumeTextures.HoveredPillBrush,
                Border = null,
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };

            return languageOptionButton;
        }

        private void UpdateSelectionMarks()
        {
            bool isSpanish = _languagePreference.IsCurrent(LanguagePreference.Spanish);
            ApplySelection(_spanishOption, _spanishMark, isSpanish);
            ApplySelection(_englishOption, _englishMark, !isSpanish);
        }

        private static void ApplySelection(LocalizedButton optionButton, Label selectionMark, bool isSelected)
        {
            VolumeTextures volumeTextures = MenuLook.GetTextures();
            selectionMark.Visible = isSelected;
            optionButton.Background = isSelected ? volumeTextures.ActivePillBrush : volumeTextures.PillBrush;
        }

        private void SpanishOptionOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            _languagePreference.Change(LanguagePreference.Spanish);
            UpdateSelectionMarks();
        }

        private void EnglishOptionOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            _languagePreference.Change(LanguagePreference.English);
            UpdateSelectionMarks();
        }

        private void BackButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
        {
            RequestedScreen = ScreenId.MainMenu;
        }
    }
}

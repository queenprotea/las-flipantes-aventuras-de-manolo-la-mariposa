using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Localization;
using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal static class ButtonFactory
    {
        internal static LocalizedButton CreatePrimaryButton(string textKey)
        {
            LocalizedButton primaryButton = CreateBaseButton(textKey);
            MenuButtonLook.ApplyPrimary(primaryButton);

            return primaryButton;
        }

        internal static LocalizedButton CreateSecondaryButton(string textKey)
        {
            LocalizedButton secondaryButton = CreateBaseButton(textKey);
            MenuButtonLook.ApplySecondary(secondaryButton);

            return secondaryButton;
        }

        internal static LocalizedButton CreateSmallSecondaryButton(string textKey)
        {
            LocalizedButton smallSecondaryButton = CreateSecondaryButton(textKey);
            smallSecondaryButton.LabelFont = Fonts.Small;
            smallSecondaryButton.Padding = MenuLayout.SmallRoundedButtonPadding;

            return smallSecondaryButton;
        }

        internal static LocalizedButton CreateDestructiveButton(string textKey)
        {
            LocalizedButton destructiveButton = CreateBaseButton(textKey);
            MenuButtonLook.ApplyDestructive(destructiveButton);

            return destructiveButton;
        }

        internal static LocalizedButton CreateLinkButton(string textKey)
        {
            var linkButton = new LocalizedButton(textKey)
            {
                LabelColor = Theme.LavenderInk,
                LabelFont = Fonts.Small,
                Padding = Metrics.LinkButtonPadding,
                Background = null,
                OverBackground = null,
                PressedBackground = null,
                Border = null,
                BorderThickness = new Thickness(0),
            };

            return linkButton;
        }

        private static LocalizedButton CreateBaseButton(string textKey)
        {
            var baseButton = new LocalizedButton(textKey)
            {
                LabelFont = Fonts.Control,
                Padding = MenuLayout.RoundedButtonPadding,
                VerticalAlignment = VerticalAlignment.Center,
            };

            return baseButton;
        }
    }
}

using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Localization;
using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal static class MenuButtonLook
    {
        internal static void ApplyPrimary(LocalizedButton button)
        {
            VolumeTextures volumeTextures = MenuLook.GetTextures();
            button.LabelColor = Theme.Surface;
            button.Background = volumeTextures.ChosenPillBrush;
            button.OverBackground = volumeTextures.ChosenPillBrush;
            button.PressedBackground = volumeTextures.ChosenPillBrush;
            button.DisabledBackground = volumeTextures.MutedPillBrush;
            RemoveFlatBorder(button);
        }

        internal static void ApplySecondary(LocalizedButton button)
        {
            VolumeTextures volumeTextures = MenuLook.GetTextures();
            button.LabelColor = Theme.Ink;
            button.Background = volumeTextures.PillBrush;
            button.OverBackground = volumeTextures.HoveredPillBrush;
            button.PressedBackground = volumeTextures.HoveredPillBrush;
            button.DisabledBackground = volumeTextures.PillBrush;
            RemoveFlatBorder(button);
        }

        internal static void ApplyDestructive(LocalizedButton button)
        {
            VolumeTextures volumeTextures = MenuLook.GetTextures();
            button.LabelColor = Theme.BlushInk;
            button.Background = volumeTextures.BlushPillBrush;
            button.OverBackground = volumeTextures.HoveredBlushPillBrush;
            button.PressedBackground = volumeTextures.HoveredBlushPillBrush;
            button.DisabledBackground = volumeTextures.BlushPillBrush;
            RemoveFlatBorder(button);
        }

        internal static void ApplyTab(LocalizedButton tabButton, bool isChosen)
        {
            if (isChosen)
            {
                ApplyPrimary(tabButton);
            }
            else
            {
                ApplySecondary(tabButton);
            }

            ApplySidePillSize(tabButton);
        }

        internal static void ApplySidePillSize(LocalizedButton sideButton)
        {
            sideButton.LabelFont = Fonts.Body;
            sideButton.LabelAlignment = HorizontalAlignment.Left;
            sideButton.Padding = MenuLayout.SidePillPadding;
            sideButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        internal static void ApplyBackPillSize(LocalizedButton backButton)
        {
            backButton.LabelFont = Fonts.Body;
            backButton.Padding = MenuLayout.BackPillPadding;
            backButton.VerticalAlignment = VerticalAlignment.Center;
        }

        internal static void ApplyPrimaryPillSize(LocalizedButton primaryButton)
        {
            primaryButton.LabelFont = Fonts.Body;
            primaryButton.LabelAlignment = HorizontalAlignment.Center;
            primaryButton.Padding = MenuLayout.PrimaryPillPadding;
            primaryButton.Width = MenuLayout.SideColumnWidth;
        }

        private static void RemoveFlatBorder(Button button)
        {
            button.Border = null;
            button.BorderThickness = new Thickness(0);
        }
    }
}

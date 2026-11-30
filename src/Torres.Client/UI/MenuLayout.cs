using Myra.Graphics2D;

namespace Torres.Client.UI
{
    internal static class MenuLayout
    {
        internal const int PlankPitch = 64;
        internal const int PlankSeamHeight = 2;
        internal const int PlankEdgeHeight = 1;

        internal const int HeaderSpacing = 12;
        internal const int HeaderBottomSpacing = 16;
        internal const int AccountNameSpacing = 1;
        internal const int AccountStatusSpacing = 4;
        internal const int AccountAvatarSize = 30;

        internal const int SideColumnWidth = 200;
        internal const int SideColumnSpacing = 12;
        internal const int SideColumnGap = 18;
        internal const int HeaderActionSpacing = 8;

        internal const int MenuCardWidth = 132;
        internal const int MenuCardHeight = 150;
        internal const int MenuCardSpacing = 18;
        internal const int MenuCardStripeHeight = 5;
        internal const int MenuCardBadgeSize = 22;
        internal const int MenuCardIconSize = 52;
        internal const int MenuCardContentSpacing = 12;
        internal const int MenuCardRowHeight = 166;
        internal const float AvailableCardOpacity = 1f;
        internal const float UnavailableCardOpacity = 0.45f;

        internal const int PlayerChipWidth = 172;
        internal const int PlayerChipHeight = 50;
        internal const int PlayerAvatarSize = 26;
        internal const int KickButtonOverhang = 8;
        internal const int KickButtonSize = 26;
        internal const int PlayerChipSpacing = 8;

        internal static Thickness BoardFramePadding { get; } = new Thickness(12);

        internal static Thickness BoardPadding { get; } = new Thickness(24, 16);

        internal static Thickness BoardMargin { get; } = new Thickness(0, 0, SideColumnWidth + SideColumnGap, 0);

        internal static Thickness AmbienceMargin { get; } = new Thickness(0, 0, 0, MenuCardRowHeight);

        internal static Thickness AccountChipPadding { get; } = new Thickness(10, 7, 16, 7);

        internal static Thickness TitleCardPadding { get; } = new Thickness(20, 11);

        internal static Thickness SidePillPadding { get; } = new Thickness(16, 14);

        internal static Thickness BackPillPadding { get; } = new Thickness(18, 10);

        internal static Thickness PrimaryPillPadding { get; } = new Thickness(22, 13);

        internal static Thickness RoundedButtonPadding { get; } = new Thickness(26, 11);

        internal static Thickness SmallRoundedButtonPadding { get; } = new Thickness(13, 8);

        internal static Thickness RoundedCardPadding { get; } = new Thickness(24, 22);

        internal static Thickness MenuCardPadding { get; } = new Thickness(10, 14);

        internal static Thickness MessageMargin { get; } = new Thickness(0, 0, 0, Metrics.FieldSpacing);

        internal static Thickness PlayerChipPadding { get; } = new Thickness(8, 6);

        internal static Thickness PlayerChipMargin { get; } = new Thickness(0, KickButtonOverhang, KickButtonOverhang, 0);

        internal static Thickness ChatCardPadding { get; } = new Thickness(6);
    }
}

using Microsoft.Xna.Framework;

using Myra.Graphics2D;

namespace Torres.Client.UI
{
    internal static class Sizes
    {
        internal const int WindowWidth = 1024;
        internal const int WindowHeight = 660;
        internal const int MenuDesignWidth = 1366;
        internal const int MenuDesignHeight = 768;

        internal const int BorderSize = 1;

        internal const int LoginCardWidth = 440;
        internal const int GameNameMaxWidth = 720;
        internal const int RegisterCardWidth = 420;
        internal const int GuestCardWidth = 420;
        internal const int LanguageCardWidth = 380;
        internal const int RecoveryCardWidth = 400;
        internal const int ProfileAvatarCardWidth = 230;
        internal const int ProfileAccountCardWidth = 360;
        internal const int RoomSideColumnWidth = 340;
        internal const int SeatSwatchSize = 16;

        internal const int LargeAvatarSize = 92;
        internal const int SmallAvatarSize = 30;

        internal const int RankingRankColumnWidth = 40;
        internal const int RankingStatisticColumnWidth = 96;
        internal const int RoomRankingRankColumnWidth = 28;
        internal const int RoomRankingStatisticColumnWidth = 64;

        internal const int EmptyStateWidth = 360;

        internal static Thickness Border { get; } = new Thickness(BorderSize);

        internal static Point MatchDesignSize { get; } = new Point(WindowWidth, WindowHeight);

        internal static Point MenuDesignSize { get; } = new Point(MenuDesignWidth, MenuDesignHeight);
    }
}

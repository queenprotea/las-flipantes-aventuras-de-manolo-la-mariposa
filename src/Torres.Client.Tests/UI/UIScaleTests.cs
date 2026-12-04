using Torres.Client.UI;

using Xunit;

namespace Torres.Client.Tests
{
    public sealed class UIScaleTests
    {
        private const int ReportedWindowWidth = 1737;
        private const int ReportedWindowHeight = 1007;
        private const float ReportedWindowScale = 1.5f;
        private const int FourKWidth = 3840;
        private const int FourKHeight = 2160;
        private const int WideWindowWidth = 2048;
        private const int SmallWindowWidth = 800;
        private const int SmallWindowHeight = 500;
        private const int BetweenStepsWidth = 1200;
        private const int BetweenStepsHeight = 800;
        private const float LowerStepScale = 1.125f;
        private const float ReportedWindowMenuScale = 1.25f;
        private const float ScaleTolerance = 0.001f;

        [Fact]
        public void Test_Compute_AtTheDesignSize_ReturnsUnscaled()
        {
            float windowScale = UIScale.Compute(Sizes.WindowWidth, Sizes.WindowHeight, Sizes.MatchDesignSize);

            Assert.Equal(UIScale.Unscaled, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_AtTheReportedWindow_ReturnsOneAndAHalf()
        {
            float windowScale = UIScale.Compute(ReportedWindowWidth, ReportedWindowHeight, Sizes.MatchDesignSize);

            Assert.Equal(ReportedWindowScale, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_OnAFourKScreen_ReturnsTheLargestScale()
        {
            float windowScale = UIScale.Compute(FourKWidth, FourKHeight, Sizes.MatchDesignSize);

            Assert.Equal(UIScale.LargestScale, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_WithAWideShortWindow_FollowsTheHeight()
        {
            float windowScale = UIScale.Compute(WideWindowWidth, Sizes.WindowHeight, Sizes.MatchDesignSize);

            Assert.Equal(UIScale.Unscaled, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_BelowTheDesignSize_ReturnsUnscaled()
        {
            float windowScale = UIScale.Compute(SmallWindowWidth, SmallWindowHeight, Sizes.MatchDesignSize);

            Assert.Equal(UIScale.Unscaled, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_BetweenTwoSteps_RoundsDownToTheLowerStep()
        {
            float windowScale = UIScale.Compute(BetweenStepsWidth, BetweenStepsHeight, Sizes.MatchDesignSize);

            Assert.Equal(LowerStepScale, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_AtThePrototypeSizeForMenus_ReturnsUnscaled()
        {
            float windowScale = UIScale.Compute(Sizes.MenuDesignWidth, Sizes.MenuDesignHeight, Sizes.MenuDesignSize);

            Assert.Equal(UIScale.Unscaled, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_AtTheReportedWindowForMenus_ReturnsOneAndAQuarter()
        {
            float windowScale = UIScale.Compute(ReportedWindowWidth, ReportedWindowHeight, Sizes.MenuDesignSize);

            Assert.Equal(ReportedWindowMenuScale, windowScale, ScaleTolerance);
        }

        [Fact]
        public void Test_Compute_AtTheMinimumWindowForMenus_ReturnsUnscaled()
        {
            float windowScale = UIScale.Compute(Sizes.WindowWidth, Sizes.WindowHeight, Sizes.MenuDesignSize);

            Assert.Equal(UIScale.Unscaled, windowScale, ScaleTolerance);
        }
    }
}

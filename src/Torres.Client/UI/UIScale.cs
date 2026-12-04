using System;

using Microsoft.Xna.Framework;

namespace Torres.Client.UI
{
    internal static class UIScale
    {
        internal const float Unscaled = 1f;
        internal const float LargestScale = 3f;

        private const float StepSize = 0.125f;

        internal static float Compute(int clientWidth, int clientHeight, Point designSize)
        {
            float widthScale = (float)clientWidth / designSize.X;
            float heightScale = (float)clientHeight / designSize.Y;
            float fittingScale = MathF.Min(widthScale, heightScale);
            float steppedScale = MathF.Floor(fittingScale / StepSize) * StepSize;
            float windowScale = Math.Clamp(steppedScale, Unscaled, LargestScale);

            return windowScale;
        }
    }
}

using System;
using System.Collections.Generic;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using Myra.Graphics2D;
using Myra.Graphics2D.TextureAtlases;

using Torres.Client.Scene;

namespace Torres.Client.UI
{
    internal sealed class VolumeTextures : IDisposable
    {
        private const int ShadowMargin = 4;
        private const float ShadowDrop = 2f;
        private const int BothSides = 2;
        private const float ShadowBlur = 4f;
        private const float ShadowOpacity = 0.14f;
        private const float LineWidth = 1f;
        private const float EdgeCoverageThreshold = 0.5f;
        private const int CardRadius = 14;
        private const int PillRadius = 12;
        private const int CircleRadius = 13;
        private const int BoardRadius = 10;
        private const int ButtonRadius = 8;
        private const int IconRadius = 26;
        private const int BadgeRadius = 11;

        private readonly List<Texture2D> _textures = new List<Texture2D>();

        internal VolumeTextures(GraphicsDevice graphicsDevice)
        {
            CardBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Surface, Theme.Surface, Theme.Line, CardRadius, true, true));
            PillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Surface, Theme.SurfaceSunken, Theme.StrongLine, PillRadius, true, true));
            HoveredPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.MintTint, Theme.MintAlt, Theme.MintLine, PillRadius, true, true));
            ChosenPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.ChosenActionTop, Theme.ChosenAction, Theme.ChosenActionLine, PillRadius, true, true));
            HintPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.HintPill, Theme.HintPill, Theme.HintPill, PillRadius, false, true));
            WinnerPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.ButterTint, Theme.Butter, Theme.ButterLine, PillRadius, true, true));
            ActivePillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.MintTint, Theme.MintAlt, Theme.ChosenAction, PillRadius, true, true));
            CircleBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Surface, Theme.SurfaceSunken, Theme.StrongLine, CircleRadius, true, false));
            MutedPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Mint, Theme.Mint, Theme.MintLine, PillRadius, true, true));
            BlushPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.BlushTint, Theme.BlushTint, Theme.Blush, PillRadius, true, true));
            HoveredBlushPillBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.BlushTint, Theme.Blush, Theme.Blush, PillRadius, true, true));
            MenuIconBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.MintTint, Theme.MintTint, Theme.Line, IconRadius, true, false));
            MenuBadgeBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Blush, Theme.Blush, Theme.Blush, BadgeRadius, false, false));
            FeaturedCardBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.FeaturedCardTop, Theme.FeaturedCard, Theme.FeaturedCardLine, CardRadius, true, true));
            BoardFrameBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.BoardFrameTop, Theme.BoardFrame, Theme.BoardFrameLine, BoardRadius, true, true));
            FreeSeatBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.FreeSeat, Theme.FreeSeat, Theme.FreeSeatLine, BoardRadius, false, true));
            FieldBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Surface, Theme.Surface, Theme.FieldLine, ButtonRadius, false, true));
            FocusedFieldBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.Surface, Theme.Surface, Theme.MintLine, ButtonRadius, false, true));
            BadgeBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.MintTint, Theme.MintTint, Theme.MintLine, PillRadius, false, true));
            NeutralBadgeBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.SurfaceAlt, Theme.SurfaceAlt, Theme.StrongLine, PillRadius, false, true));
            TintedCardBrush = CreatePanel(graphicsDevice, new PanelLook(Theme.SurfaceSunken, Theme.SurfaceAlt, Theme.StrongLine, CardRadius, true, true));
            PetalLineImages = CreatePetalImages(graphicsDevice, 0f);
            PetalFillImages = CreatePetalImages(graphicsDevice, FlowerClockShapes.PetalLineFraction);
            FlowerCenterImage = new TextureRegion(CreateTexture(graphicsDevice, MatchLayout.FlowerClockSize, FlowerClockShapes.CreateCenter()));
        }

        internal IBrush CardBrush { get; }

        internal IBrush PillBrush { get; }

        internal IBrush HoveredPillBrush { get; }

        internal IBrush ChosenPillBrush { get; }

        internal IBrush HintPillBrush { get; }

        internal IBrush ActivePillBrush { get; }

        internal IBrush WinnerPillBrush { get; }

        internal IBrush CircleBrush { get; }

        internal IBrush MutedPillBrush { get; }

        internal IBrush BlushPillBrush { get; }

        internal IBrush HoveredBlushPillBrush { get; }

        internal IBrush MenuIconBrush { get; }

        internal IBrush MenuBadgeBrush { get; }

        internal IBrush FeaturedCardBrush { get; }

        internal IBrush BoardFrameBrush { get; }

        internal IBrush FreeSeatBrush { get; }

        internal IBrush FieldBrush { get; }

        internal IBrush FocusedFieldBrush { get; }

        internal IBrush BadgeBrush { get; }

        internal IBrush NeutralBadgeBrush { get; }

        internal IBrush TintedCardBrush { get; }

        internal IReadOnlyList<TextureRegion> PetalLineImages { get; }

        internal IReadOnlyList<TextureRegion> PetalFillImages { get; }

        internal TextureRegion FlowerCenterImage { get; }

        public void Dispose()
        {
            foreach (Texture2D texture in _textures)
            {
                texture.Dispose();
            }
        }

        private static float FindRoundedDistance(Vector2 pixelPoint, Vector2 shapeCenter, RoundedShape roundedShape)
        {
            Vector2 centerOffset = pixelPoint - shapeCenter;
            Vector2 innerOffset = new Vector2(Math.Abs(centerOffset.X), Math.Abs(centerOffset.Y)) - (roundedShape.HalfSize - new Vector2(roundedShape.CornerRadius));
            Vector2 cornerOffset = Vector2.Max(Vector2.Zero, innerOffset);
            float roundedDistance = cornerOffset.Length() + Math.Min(Math.Max(innerOffset.X, innerOffset.Y), 0f) - roundedShape.CornerRadius;

            return roundedDistance;
        }

        private static Color BlendOver(Color upperColor, float upperCoverage, Color lowerColor)
        {
            var blendedColor = new Color((upperColor.ToVector4() * upperCoverage) + (lowerColor.ToVector4() * (1f - upperCoverage)));

            return blendedColor;
        }

        private NinePatchRegion CreatePanel(GraphicsDevice graphicsDevice, PanelLook panelLook)
        {
            int shadowMargin = panelLook.HasShadow ? ShadowMargin : 0;
            int inset = panelLook.CornerRadius + shadowMargin;
            int textureSize = (inset * BothSides) + 1;
            var shapeCenter = new Vector2(textureSize * SceneValues.HalfFactor);
            var halfSize = new Vector2((textureSize * SceneValues.HalfFactor) - shadowMargin);
            var roundedShape = new RoundedShape(textureSize, shapeCenter, halfSize, panelLook.CornerRadius);
            var pixels = new Color[textureSize * textureSize];
            for (var row = 0; row < textureSize; row++)
            {
                for (var column = 0; column < textureSize; column++)
                {
                    var pixelPoint = new Vector2(column + SceneValues.PixelCenter, row + SceneValues.PixelCenter);
                    pixels[(row * textureSize) + column] = ShadePixel(pixelPoint, roundedShape, panelLook);
                }
            }

            Texture2D panelTexture = CreateTexture(graphicsDevice, textureSize, pixels);
            var panelBrush = new NinePatchRegion(panelTexture, new Rectangle(0, 0, textureSize, textureSize), new Thickness(inset));

            return panelBrush;
        }

        private static Color ShadePixel(Vector2 pixelPoint, RoundedShape roundedShape, PanelLook panelLook)
        {
            var pixelRow = (int)pixelPoint.Y;
            float verticalFraction = (float)pixelRow / roundedShape.TextureSize;
            Color fillColor = Color.Lerp(panelLook.TopColor, panelLook.BottomColor, verticalFraction);
            float shapeDistance = FindRoundedDistance(pixelPoint, roundedShape.Center, roundedShape);
            Color pixelColor = Color.Transparent;
            if (panelLook.HasShadow)
            {
                float shadowDistance = FindRoundedDistance(pixelPoint, roundedShape.Center + new Vector2(0f, ShadowDrop), roundedShape);
                float shadowAlpha = ShadowOpacity * MathHelper.Clamp(EdgeCoverageThreshold - (shadowDistance / (ShadowBlur * BothSides)), 0f, 1f);
                pixelColor = Theme.PanelShadow * shadowAlpha;
            }

            float fillCoverage = MathHelper.Clamp(EdgeCoverageThreshold - shapeDistance, 0f, 1f);
            Color surfaceColor = fillColor;
            if (panelLook.HasLine)
            {
                float innerCoverage = MathHelper.Clamp(EdgeCoverageThreshold - (shapeDistance + LineWidth), 0f, 1f);
                surfaceColor = Color.Lerp(panelLook.LineColor, fillColor, innerCoverage);
            }

            Color shadedColor = BlendOver(surfaceColor, fillCoverage, pixelColor);

            return shadedColor;
        }

        private List<TextureRegion> CreatePetalImages(GraphicsDevice graphicsDevice, float insetFraction)
        {
            var petalImages = new List<TextureRegion>();
            for (var petalIndex = 0; petalIndex < FlowerClockShapes.PetalCount; petalIndex++)
            {
                petalImages.Add(new TextureRegion(CreateTexture(graphicsDevice, MatchLayout.FlowerClockSize, FlowerClockShapes.CreatePetalMask(petalIndex, insetFraction))));
            }

            return petalImages;
        }

        private Texture2D CreateTexture(GraphicsDevice graphicsDevice, int textureSize, Color[] pixels)
        {
            var texture = new Texture2D(graphicsDevice, textureSize, textureSize);
            texture.SetData(pixels);
            _textures.Add(texture);

            return texture;
        }
    }
}

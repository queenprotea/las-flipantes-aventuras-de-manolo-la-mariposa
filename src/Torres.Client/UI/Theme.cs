using Microsoft.Xna.Framework;

using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;

namespace Torres.Client.UI
{
    internal static class Theme
    {
        internal static Color Surface { get; } = new Color(0xFF, 0xFF, 0xFF);
        internal static Color SurfaceAlt { get; } = new Color(0xED, 0xF3, 0xE6);
        internal static Color SurfaceSunken { get; } = new Color(0xF9, 0xFB, 0xF5);

        internal static Color Line { get; } = new Color(0xE2, 0xEA, 0xDA);
        internal static Color StrongLine { get; } = new Color(0xCF, 0xDC, 0xC4);
        internal static Color FieldLine { get; } = new Color(0x7A, 0x90, 0x70);

        internal static Color Ink { get; } = new Color(0x37, 0x47, 0x3C);
        internal static Color SoftInk { get; } = new Color(0x5F, 0x71, 0x65);
        internal static Color MutedInk { get; } = new Color(0x8D, 0xA0, 0x93);
        internal static Color BoardSoftInk { get; } = new Color(0x6B, 0x56, 0x3A);

        internal static Color Mint { get; } = new Color(0xA8, 0xD5, 0xBA);
        internal static Color MintAlt { get; } = new Color(0xDC, 0xEF, 0xE2);
        internal static Color MintTint { get; } = new Color(0xF0, 0xF8, 0xF2);
        internal static Color MintInk { get; } = new Color(0x22, 0x40, 0x2F);
        internal static Color MintLine { get; } = new Color(0x84, 0xC1, 0xA0);

        internal static Color Lavender { get; } = new Color(0xC9, 0xC2, 0xEC);
        internal static Color LavenderInk { get; } = new Color(0x3B, 0x35, 0x68);
        internal static Color LavenderLine { get; } = new Color(0xA7, 0x9D, 0xDD);

        internal static Color Butter { get; } = new Color(0xF7, 0xE9, 0xB0);
        internal static Color ButterTint { get; } = new Color(0xFC, 0xF6, 0xDF);
        internal static Color ButterInk { get; } = new Color(0x6B, 0x5A, 0x20);
        internal static Color ButterLine { get; } = new Color(0xE2, 0xBE, 0x5C);

        internal static Color Blush { get; } = new Color(0xF5, 0xC9, 0xC6);
        internal static Color BlushTint { get; } = new Color(0xFB, 0xEA, 0xE8);
        internal static Color BlushInk { get; } = new Color(0x8E, 0x4B, 0x47);

        internal static Color ChosenActionTop { get; } = new Color(0x7C, 0xC7, 0x9A);
        internal static Color ChosenAction { get; } = new Color(0x5F, 0xB3, 0x7F);
        internal static Color ChosenActionLine { get; } = new Color(0x4E, 0x9C, 0x6C);
        internal static Color HintPill { get; } = new Color(0x4E, 0x5D, 0x53);
        internal static Color PanelShadow { get; } = new Color(0x37, 0x47, 0x3C);
        internal static Color ClockPetal { get; } = new Color(0xE8, 0xA1, 0xA8);
        internal static Color ClockPetalLine { get; } = new Color(0xC7, 0x7F, 0x88);
        internal static Color ClockPetalWithered { get; } = new Color(0xC4, 0xA4, 0x86);
        internal static Color ClockPetalLast { get; } = new Color(0xD0, 0x63, 0x6E);
        internal static Color ClockPetalLastLine { get; } = new Color(0xA8, 0x46, 0x52);
        internal static Color MatchBackground { get; } = new Color(0xF7, 0xFA, 0xF3);
        internal static Color PointsInk { get; } = new Color(0x3A, 0x7C, 0xA8);
        internal static Color CardLine { get; } = new Color(0xCF, 0xDC, 0xC4);
        internal static Color CaterpillarCardStripe { get; } = new Color(0xA7, 0x9D, 0xDD);
        internal static Color PointsCardStripe { get; } = new Color(0xF2, 0xC4, 0x6B);
        internal static Color FlowerCardStripe { get; } = new Color(0xE8, 0xA1, 0xA8);

        internal static Color SeatGreen { get; } = new Color(0x2F, 0x8A, 0x55);
        internal static Color SeatBlue { get; } = new Color(0x5E, 0x9B, 0xD6);
        internal static Color SeatRed { get; } = new Color(0xE8, 0x74, 0x6B);
        internal static Color SeatYellow { get; } = new Color(0xE8, 0xC1, 0x3E);

        internal static Color TablePlank { get; } = new Color(0xD9, 0xBD, 0x93);
        internal static Color TablePlankSeam { get; } = new Color(0xC4, 0xA3, 0x75);
        internal static Color TablePlankEdge { get; } = new Color(0xD2, 0xB4, 0x86);
        internal static Color FreeSeat { get; } = new Color(0xEC, 0xDE, 0xC9);
        internal static Color FreeSeatLine { get; } = new Color(0xC4, 0xA3, 0x75);
        internal static Color BoardFrameTop { get; } = new Color(0xE9, 0xD1, 0xA6);
        internal static Color BoardFrame { get; } = new Color(0xDF, 0xC2, 0x92);
        internal static Color BoardFrameLine { get; } = new Color(0xC2, 0x9E, 0x6C);
        internal static Color BoardSurface { get; } = new Color(0xEB, 0xD7, 0xB4);
        internal static Color FeaturedCardTop { get; } = new Color(0x9C, 0xD3, 0xB2);
        internal static Color FeaturedCard { get; } = new Color(0x8C, 0xCB, 0xA5);
        internal static Color FeaturedCardLine { get; } = new Color(0x6F, 0xB2, 0x8A);

        internal static IBrush SurfaceBrush { get; } = new SolidBrush(Surface);
        internal static IBrush MatchBackgroundBrush { get; } = new SolidBrush(MatchBackground);
        internal static IBrush SurfaceAltBrush { get; } = new SolidBrush(SurfaceAlt);
        internal static IBrush SurfaceSunkenBrush { get; } = new SolidBrush(SurfaceSunken);
        internal static IBrush LineBrush { get; } = new SolidBrush(Line);
        internal static IBrush StrongLineBrush { get; } = new SolidBrush(StrongLine);
        internal static IBrush MintTintBrush { get; } = new SolidBrush(MintTint);
        internal static IBrush MintLineBrush { get; } = new SolidBrush(MintLine);
        internal static IBrush LavenderLineBrush { get; } = new SolidBrush(LavenderLine);
        internal static IBrush BlushBrush { get; } = new SolidBrush(Blush);
        internal static IBrush BlushTintBrush { get; } = new SolidBrush(BlushTint);
        internal static IBrush SeatGreenBrush { get; } = new SolidBrush(SeatGreen);
        internal static IBrush SeatBlueBrush { get; } = new SolidBrush(SeatBlue);
        internal static IBrush SeatRedBrush { get; } = new SolidBrush(SeatRed);
        internal static IBrush SeatYellowBrush { get; } = new SolidBrush(SeatYellow);
        internal static IBrush ChosenActionLineBrush { get; } = new SolidBrush(ChosenActionLine);
        internal static IBrush BoardSurfaceBrush { get; } = new SolidBrush(BoardSurface);
        internal static IBrush ButterLineBrush { get; } = new SolidBrush(ButterLine);
    }
}

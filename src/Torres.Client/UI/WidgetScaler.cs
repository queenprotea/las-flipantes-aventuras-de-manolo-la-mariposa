using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using Myra.Graphics2D.UI;

namespace Torres.Client.UI
{
    internal sealed class WidgetScaler
    {
        private readonly ConditionalWeakTable<Widget, WidgetScaleState> _scaleStatesByWidget = new ConditionalWeakTable<Widget, WidgetScaleState>();
        private readonly ConditionalWeakTable<Proportion, ScaledValue<int>> _pixelSizesByProportion = new ConditionalWeakTable<Proportion, ScaledValue<int>>();

        internal void Apply(Widget rootWidget, float scale)
        {
            ApplyToWidget(rootWidget, scale);
            foreach (Widget childWidget in rootWidget.GetChildren(true))
            {
                ApplyToWidget(childWidget, scale);
            }
        }

        private static WidgetScaleState CreateScaleState(Widget widget)
        {
            var widgetScaleState = new WidgetScaleState(widget);

            return widgetScaleState;
        }

        private static ScaledValue<int> CreatePixelSize(Proportion proportion)
        {
            var pixelSize = new ScaledValue<int>(ReadPixels(proportion));

            return pixelSize;
        }

        private static int ReadPixels(Proportion proportion)
        {
            int pixels = (int)MathF.Round(proportion.Value);

            return pixels;
        }

        private static int ScalePixels(int pixels, float scale)
        {
            int scaledPixels = (int)MathF.Round(pixels * scale);

            return scaledPixels;
        }

        private void ApplyToWidget(Widget widget, float scale)
        {
            WidgetScaleState widgetScaleState = _scaleStatesByWidget.GetValue(widget, CreateScaleState);
            widgetScaleState.Apply(widget, scale);
            if (widget is Grid grid)
            {
                ApplyToColumns(grid.ColumnsProportions, scale);
            }
        }

        private void ApplyToColumns(IEnumerable<Proportion> columnProportions, float scale)
        {
            foreach (Proportion columnProportion in columnProportions)
            {
                if (columnProportion.Type == ProportionType.Pixels)
                {
                    ApplyToPixelProportion(columnProportion, scale);
                }
            }
        }

        private void ApplyToPixelProportion(Proportion proportion, float scale)
        {
            ScaledValue<int> pixelSize = _pixelSizesByProportion.GetValue(proportion, CreatePixelSize);
            int currentPixels = ReadPixels(proportion);
            int scaledPixels = pixelSize.Follow(currentPixels, scale, ScalePixels);
            if (scaledPixels != currentPixels)
            {
                proportion.Value = scaledPixels;
            }
        }
    }
}

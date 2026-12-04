using System;

using FontStashSharp;

using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace Torres.Client.UI
{
    internal sealed class WidgetScaleState
    {
        private const int NoSpacing = 0;

        private readonly ScaledValue<int?> _width;
        private readonly ScaledValue<int?> _height;
        private readonly ScaledValue<int?> _minimumHeight;
        private readonly ScaledValue<int?> _maximumWidth;
        private readonly ScaledValue<Thickness> _margin;
        private readonly ScaledValue<Thickness> _padding;
        private readonly ScaledValue<int> _spacing;
        private readonly ScaledValue<int> _columnSpacing;
        private readonly ScaledValue<int> _rowSpacing;
        private readonly ScaledValue<SpriteFontBase?> _font;

        internal WidgetScaleState(Widget widget)
        {
            _width = new ScaledValue<int?>(widget.Width);
            _height = new ScaledValue<int?>(widget.Height);
            _minimumHeight = new ScaledValue<int?>(widget.MinHeight);
            _maximumWidth = new ScaledValue<int?>(widget.MaxWidth);
            _margin = new ScaledValue<Thickness>(widget.Margin);
            _padding = new ScaledValue<Thickness>(widget.Padding);
            _spacing = new ScaledValue<int>(FindSpacing(widget));
            _columnSpacing = new ScaledValue<int>(FindColumnSpacing(widget));
            _rowSpacing = new ScaledValue<int>(FindRowSpacing(widget));
            _font = new ScaledValue<SpriteFontBase?>(FindFont(widget));
        }

        internal void Apply(Widget widget, float scale)
        {
            widget.Width = _width.Follow(widget.Width, scale, ScaleLength);
            widget.Height = _height.Follow(widget.Height, scale, ScaleLength);
            widget.MinHeight = _minimumHeight.Follow(widget.MinHeight, scale, ScaleLength);
            widget.MaxWidth = _maximumWidth.Follow(widget.MaxWidth, scale, ScaleLength);
            widget.Margin = _margin.Follow(widget.Margin, scale, ScaleThickness);
            widget.Padding = _padding.Follow(widget.Padding, scale, ScaleThickness);
            if (widget is StackPanel stackPanel)
            {
                ApplySpacing(stackPanel, scale);
            }
            else if (widget is Grid grid)
            {
                ApplyGridSpacing(grid, scale);
            }

            if (widget is Label label)
            {
                ApplyLabelFont(label, scale);
            }
            else if (widget is TextBox textBox)
            {
                ApplyTextBoxFont(textBox, scale);
            }
        }

        private static int FindSpacing(Widget widget)
        {
            int spacing = NoSpacing;
            if (widget is StackPanel stackPanel)
            {
                spacing = stackPanel.Spacing;
            }

            return spacing;
        }

        private static int FindColumnSpacing(Widget widget)
        {
            int columnSpacing = NoSpacing;
            if (widget is Grid grid)
            {
                columnSpacing = grid.ColumnSpacing;
            }

            return columnSpacing;
        }

        private static int FindRowSpacing(Widget widget)
        {
            int rowSpacing = NoSpacing;
            if (widget is Grid grid)
            {
                rowSpacing = grid.RowSpacing;
            }

            return rowSpacing;
        }

        private static SpriteFontBase? FindFont(Widget widget)
        {
            SpriteFontBase? font = null;
            if (widget is Label label)
            {
                font = label.Font;
            }
            else if (widget is TextBox textBox)
            {
                font = textBox.Font;
            }

            return font;
        }

        private static int ScaleSize(int size, float scale)
        {
            int scaledSize = (int)MathF.Round(size * scale);

            return scaledSize;
        }

        private static int? ScaleLength(int? length, float scale)
        {
            int? scaledLength = null;
            if (length is int knownLength)
            {
                scaledLength = ScaleSize(knownLength, scale);
            }

            return scaledLength;
        }

        private static int ScaleSpacing(int spacing, float scale)
        {
            int scaledSpacing = ScaleSize(spacing, scale);

            return scaledSpacing;
        }

        private static Thickness ScaleThickness(Thickness thickness, float scale)
        {
            var scaledThickness = new Thickness(
                ScaleSize(thickness.Left, scale),
                ScaleSize(thickness.Top, scale),
                ScaleSize(thickness.Right, scale),
                ScaleSize(thickness.Bottom, scale));

            return scaledThickness;
        }

        private static SpriteFontBase? ScaleFont(SpriteFontBase? font, float scale)
        {
            SpriteFontBase? scaledFont = font;
            if (font is DynamicSpriteFont dynamicFont)
            {
                scaledFont = dynamicFont.FontSystem.GetFont(MathF.Round(dynamicFont.FontSize * scale));
            }

            return scaledFont;
        }

        private void ApplySpacing(StackPanel stackPanel, float scale)
        {
            int scaledSpacing = _spacing.Follow(stackPanel.Spacing, scale, ScaleSpacing);
            if (scaledSpacing != stackPanel.Spacing)
            {
                stackPanel.Spacing = scaledSpacing;
            }
        }

        private void ApplyGridSpacing(Grid grid, float scale)
        {
            int scaledColumnSpacing = _columnSpacing.Follow(grid.ColumnSpacing, scale, ScaleSpacing);
            if (scaledColumnSpacing != grid.ColumnSpacing)
            {
                grid.ColumnSpacing = scaledColumnSpacing;
            }

            int scaledRowSpacing = _rowSpacing.Follow(grid.RowSpacing, scale, ScaleSpacing);
            if (scaledRowSpacing != grid.RowSpacing)
            {
                grid.RowSpacing = scaledRowSpacing;
            }
        }

        private void ApplyLabelFont(Label label, float scale)
        {
            SpriteFontBase? scaledFont = _font.Follow(label.Font, scale, ScaleFont);
            if ((scaledFont is SpriteFontBase knownFont) && !ReferenceEquals(knownFont, label.Font))
            {
                label.Font = knownFont;
            }
        }

        private void ApplyTextBoxFont(TextBox textBox, float scale)
        {
            SpriteFontBase? scaledFont = _font.Follow(textBox.Font, scale, ScaleFont);
            if ((scaledFont is SpriteFontBase knownFont) && !ReferenceEquals(knownFont, textBox.Font))
            {
                textBox.Font = knownFont;
            }
        }
    }
}

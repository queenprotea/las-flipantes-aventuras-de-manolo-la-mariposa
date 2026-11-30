using Microsoft.Xna.Framework;

using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal sealed class PlankBackdrop : Widget
    {
        private const int PlankColorCount = 2;

        internal PlankBackdrop()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
        }

        public override void InternalRender(RenderContext context)
        {
            Rectangle backdropBounds = ActualBounds;
            for (var plankTop = backdropBounds.Top; plankTop < backdropBounds.Bottom; plankTop += MenuLayout.PlankPitch)
            {
                bool isAlternatePlank = ((plankTop - backdropBounds.Top) / MenuLayout.PlankPitch % PlankColorCount) != 0;
                Color plankColor = isAlternatePlank ? Theme.TablePlankAlt : Theme.TablePlank;
                var plankBounds = new Rectangle(backdropBounds.Left, plankTop, backdropBounds.Width, MenuLayout.PlankPitch);
                var seamBounds = new Rectangle(backdropBounds.Left, plankTop, backdropBounds.Width, MenuLayout.PlankSeamHeight);
                context.FillRectangle(plankBounds, plankColor);
                context.FillRectangle(seamBounds, Theme.TablePlankSeam);
            }
        }
    }
}

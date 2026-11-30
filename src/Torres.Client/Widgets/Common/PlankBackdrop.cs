using Microsoft.Xna.Framework;

using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal sealed class PlankBackdrop : Widget
    {
        internal PlankBackdrop()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
        }

        public override void InternalRender(RenderContext context)
        {
            Rectangle backdropBounds = ActualBounds;
            context.FillRectangle(backdropBounds, Theme.TablePlank);
            int firstSeamTop = backdropBounds.Top + MenuLayout.PlankPitch - MenuLayout.PlankSeamHeight;
            for (var seamTop = firstSeamTop; seamTop < backdropBounds.Bottom; seamTop += MenuLayout.PlankPitch)
            {
                var seamBounds = new Rectangle(backdropBounds.Left, seamTop, backdropBounds.Width, MenuLayout.PlankSeamHeight);
                var edgeBounds = new Rectangle(backdropBounds.Left, seamTop + MenuLayout.PlankSeamHeight, backdropBounds.Width, MenuLayout.PlankEdgeHeight);
                context.FillRectangle(seamBounds, Theme.TablePlankSeam);
                context.FillRectangle(edgeBounds, Theme.TablePlankEdge);
            }
        }
    }
}

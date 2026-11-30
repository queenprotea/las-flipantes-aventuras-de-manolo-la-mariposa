using Myra.Graphics2D.UI;

using Torres.Client.Localization;
using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal sealed class MenuFrame
    {
        private readonly VerticalStackPanel _sideColumn = new VerticalStackPanel
        {
            Spacing = MenuLayout.SideColumnSpacing,
            Width = MenuLayout.SideColumnWidth,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
        };

        private readonly HorizontalStackPanel _headerActions = new HorizontalStackPanel
        {
            Spacing = MenuLayout.HeaderActionSpacing,
            VerticalAlignment = VerticalAlignment.Center,
        };

        private readonly Widget _boardArea;

        internal MenuFrame(Widget boardContent, bool hasBoard)
        {
            Root = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            _boardArea = boardContent;
            if (hasBoard)
            {
                _boardArea = CreateBoard(boardContent);
            }

            Root.Widgets.Add(_boardArea);
            Root.Widgets.Add(_sideColumn);
        }

        internal Panel Root { get; }

        internal Widget HeaderActions => _headerActions;

        internal void AddHeaderButton(LocalizedButton headerButton)
        {
            MenuButtonLook.ApplyBackPillSize(headerButton);
            _headerActions.Widgets.Add(headerButton);
        }

        internal void AddSideAction(LocalizedButton sideAction)
        {
            MenuButtonLook.ApplySidePillSize(sideAction);
            AddSideWidget(sideAction);
        }

        internal void AddSideWidget(Widget sideWidget)
        {
            _boardArea.Margin = MenuLayout.BoardMargin;
            _sideColumn.Widgets.Add(sideWidget);
        }

        internal void SetPrimaryButton(LocalizedButton primaryButton)
        {
            MenuButtonLook.ApplyPrimaryPillSize(primaryButton);
            primaryButton.HorizontalAlignment = HorizontalAlignment.Right;
            primaryButton.VerticalAlignment = VerticalAlignment.Bottom;
            _boardArea.Margin = MenuLayout.BoardMargin;
            Root.Widgets.Add(primaryButton);
        }

        private static Panel CreateBoard(Widget boardContent)
        {
            var boardSurface = new Panel
            {
                Padding = MenuLayout.BoardPadding,
                Background = Theme.BoardSurfaceBrush,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            boardSurface.Widgets.Add(boardContent);

            var board = new Panel
            {
                Padding = MenuLayout.BoardFramePadding,
                Background = MenuLook.GetTextures().BoardFrameBrush,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            board.Widgets.Add(boardSurface);

            return board;
        }
    }
}

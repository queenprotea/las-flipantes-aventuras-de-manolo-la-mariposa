using Myra.Graphics2D.UI;

using Torres.Client.Localization;
using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal sealed class RoomCodePill
    {
        private readonly Label _roomCodeLabel = new Label { SupportsCommands = false };

        internal RoomCodePill(VolumeTextures volumeTextures)
        {
            var roomLabel = new LocalizedLabel(TextKeys.Room.HeaderLabel)
            {
                Font = Fonts.Small,
                TextColor = Theme.SoftInk,
            };
            _roomCodeLabel.Font = Fonts.Small;
            _roomCodeLabel.TextColor = Theme.Ink;

            var pillRow = new HorizontalStackPanel { Spacing = MatchLayout.RoomPillSpacing };
            pillRow.Widgets.Add(roomLabel);
            pillRow.Widgets.Add(_roomCodeLabel);

            var roomPill = new Panel
            {
                Padding = MatchLayout.TableLabelPadding,
                Background = volumeTextures.PillBrush,
                VerticalAlignment = VerticalAlignment.Top,
            };
            roomPill.Widgets.Add(pillRow);
            Root = roomPill;
        }

        internal Widget Root { get; }

        internal void ShowRoomCode(string roomCode)
        {
            _roomCodeLabel.Text = roomCode;
        }

        internal HorizontalStackPanel CreateForfeitRow(Widget forfeitRoot)
        {
            forfeitRoot.MaxWidth = MatchLayout.ActionColumnWidth;
            forfeitRoot.VerticalAlignment = VerticalAlignment.Top;
            var forfeitRow = new HorizontalStackPanel
            {
                Spacing = MatchLayout.HeaderCardSpacing,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            forfeitRow.Widgets.Add(Root);
            forfeitRow.Widgets.Add(forfeitRoot);

            return forfeitRow;
        }
    }
}

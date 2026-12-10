using Myra.Graphics2D;
using Myra.Graphics2D.UI;

using Torres.Client.Localization;
using Torres.Client.UI;

namespace Torres.Client.Widgets
{
    internal sealed class FailureNotice : VerticalStackPanel
    {
        private const int TopSpacing = 14;

        private readonly LocalizedLabel _titleLabel = new LocalizedLabel(TextKeys.Common.ServerErrorTitle)
        {
            Font = Fonts.Body,
            TextColor = Theme.BlushInk,
            Wrap = true,
        };

        private readonly LocalizedLabel _detailLabel = LabelFactory.CreateParagraph(TextKeys.Common.ServerErrorDetail);

        internal FailureNotice(LocalizedButton retryButton)
        {
            var failureBox = new VerticalStackPanel
            {
                Padding = Metrics.CardPadding,
                Background = Theme.BlushTintBrush,
                Border = Theme.BlushBrush,
                BorderThickness = Sizes.Border,
            };
            failureBox.Widgets.Add(_titleLabel);
            failureBox.Widgets.Add(_detailLabel);

            Spacing = Metrics.FieldSpacing;
            Margin = new Thickness(0, TopSpacing, 0, 0);
            Visible = false;
            Widgets.Add(failureBox);
            Widgets.Add(retryButton);
        }

        internal void Show(bool hasServerAnswered)
        {
            _titleLabel.TextKey = hasServerAnswered ? TextKeys.Common.ServiceUnavailableTitle : TextKeys.Common.ServerErrorTitle;
            _detailLabel.TextKey = hasServerAnswered ? TextKeys.Common.ServiceUnavailableDetail : TextKeys.Common.ServerErrorDetail;
            Visible = true;
        }
    }
}

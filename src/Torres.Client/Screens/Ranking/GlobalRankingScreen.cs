using System.Collections.Generic;

using Game.Contracts;

using Microsoft.Xna.Framework;

using Myra.Events;
using Myra.Graphics2D.UI;

using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class GlobalRankingScreen : Screen
    {
        private static readonly IReadOnlyList<RankingColumn> _statisticColumns = new RankingColumn[]
        {
            new RankingColumn(TextKeys.GlobalRanking.WinsColumn, Sizes.RankingStatisticColumnWidth),
            new RankingColumn(TextKeys.GlobalRanking.PointsColumn, Sizes.RankingStatisticColumnWidth),
            new RankingColumn(TextKeys.GlobalRanking.MatchesColumn, Sizes.RankingStatisticColumnWidth),
        };

        private readonly GlobalRankingFlow _rankingFlow;
        private readonly VerticalStackPanel _contentPlaceholder = new VerticalStackPanel { Visible = false };
        private readonly LocalizedLabel _loadingLabel = LabelFactory.CreateBoardHint(TextKeys.GlobalRanking.LoadingLabel);
        private readonly VerticalStackPanel _failureNotice;

        internal GlobalRankingScreen(GlobalRankingFlow rankingFlow)
            : base(TextKeys.GlobalRanking.HeaderLabel, true)
        {
            _rankingFlow = rankingFlow;
            _failureNotice = BuildFailureNotice();
        }

        internal override bool UsesMenuLook => true;

        internal override void Update(GameTime gameTime)
        {
            GlobalRankingOutcome? outcome = _rankingFlow.TakeOutcome();
            if (outcome is null)
            {
                return;
            }

            _loadingLabel.Visible = false;
            if (outcome.Entries is List<RankingEntry> entries)
            {
                RenderEntries(entries);
            }
            else
            {
                _failureNotice.Visible = true;
            }
        }

        protected override Widget Build()
        {
            VerticalStackPanel pagePanel = PanelFactory.CreatePage();
            pagePanel.Widgets.Add(_loadingLabel);
            pagePanel.Widgets.Add(_contentPlaceholder);
            StackPanel.SetProportionType(_contentPlaceholder, ProportionType.Fill);
            pagePanel.Widgets.Add(_failureNotice);

            LocalizedButton backButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.BackToMenuButton);
            backButton.Click += BackButtonOnClick;
            var menuFrame = new MenuFrame(pagePanel, true);
            menuFrame.AddHeaderButton(backButton);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private void RenderEntries(List<RankingEntry> entries)
        {
            _contentPlaceholder.Widgets.Clear();

            if (entries.Count == 0)
            {
                _contentPlaceholder.Widgets.Add(PanelFactory.CreateEmptyState(TextKeys.GlobalRanking.EmptyStateTitle));
            }
            else
            {
                int? stretchedTableWidth = null;
                var rankingTable = new RankingTableView(stretchedTableWidth, Sizes.RankingRankColumnWidth, _statisticColumns, CreateRankingRows(entries));
                _contentPlaceholder.Widgets.Add(PanelFactory.CreateSheet(rankingTable.Root));
            }

            _contentPlaceholder.Visible = true;
        }

        private VerticalStackPanel BuildFailureNotice()
        {
            LocalizedButton retryButton = ButtonFactory.CreatePrimaryButton(TextKeys.Common.RetryButton);
            retryButton.Click += RetryButtonOnClick;

            VerticalStackPanel failureNotice = PanelFactory.CreateFailureNotice(retryButton);

            return failureNotice;
        }

        private List<RankingRow> CreateRankingRows(List<RankingEntry> entries)
        {
            var rankingRows = new List<RankingRow>();
            for (var i = 0; i < entries.Count; i++)
            {
                rankingRows.Add(CreateRankingRow(entries[i], i + 1));
            }

            return rankingRows;
        }

        private RankingRow CreateRankingRow(RankingEntry entry, int rank)
        {
            SeatColor? noSeatColor = null;
            var rankingRow = new RankingRow(rank, entry.PlayerName, _rankingFlow.IsCurrentPlayer(entry.PlayerName), noSeatColor, new int[] { entry.Wins, entry.Points, entry.Matches });

            return rankingRow;
        }

        private void BackButtonOnClick(object sender, MyraEventArgs e)
        {
            RequestedScreen = ScreenId.MainMenu;
        }

        private void RetryButtonOnClick(object sender, MyraEventArgs e)
        {
            _rankingFlow.Retry();
            _failureNotice.Visible = false;
            _loadingLabel.Visible = true;
        }
    }
}

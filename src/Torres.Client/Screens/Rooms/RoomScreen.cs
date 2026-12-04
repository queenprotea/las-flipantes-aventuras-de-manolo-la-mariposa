using System;
using System.Collections.Generic;

using Game.Contracts;

using Microsoft.Xna.Framework;

using Myra.Events;
using Myra.Graphics2D.UI;

using Torres.Client.Avatars;
using Torres.Client.Flows;
using Torres.Client.Localization;
using Torres.Client.UI;
using Torres.Client.Widgets;

namespace Torres.Client.Screens
{
    internal sealed class RoomScreen : Screen
    {
        private const int CodeCopiedSeconds = 2;

        private static readonly TimeSpan _codeCopiedDuration = TimeSpan.FromSeconds(CodeCopiedSeconds);
        private static readonly IReadOnlyList<RankingColumn> _rankingStatisticColumns = new RankingColumn[]
        {
            new RankingColumn(TextKeys.GlobalRanking.PointsColumn, Sizes.RoomRankingStatisticColumnWidth),
            new RankingColumn(TextKeys.GlobalRanking.WinsColumn, Sizes.RoomRankingStatisticColumnWidth),
        };

        private readonly RoomFlow _roomFlow;
        private readonly NoticeBox _noticeBox = new NoticeBox();
        private readonly Label _codeLabel = new Label
        {
            SupportsCommands = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        private readonly LocalizedLabel _visibilityLabel = new LocalizedLabel(TextKeys.Room.PublicBadge);
        private readonly LocalizedLabel _occupancyLabel = new LocalizedLabel(TextKeys.Room.OccupancyLabel);
        private readonly LocalizedLabel _activeCountLabel = new LocalizedLabel(TextKeys.Room.ActiveCountLabel);
        private readonly LocalizedLabel _codeCopiedLabel = new LocalizedLabel(TextKeys.Room.CodeCopiedNotice)
        {
            Visible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        private readonly VerticalStackPanel _roomDetails = new VerticalStackPanel { VerticalAlignment = VerticalAlignment.Center };
        private readonly Button _roomSummary = new Button();
        private readonly HorizontalStackPanel _headerLead = new HorizontalStackPanel
        {
            Spacing = MenuLayout.PlayerChipSpacing,
            VerticalAlignment = VerticalAlignment.Center,
        };

        private readonly Panel _hostOnlyHint = new Panel
        {
            Padding = MatchLayout.HintPillPadding,
            HorizontalAlignment = HorizontalAlignment.Center,
            Visible = false,
        };

        private readonly Panel _rankingPlaceholder = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        private readonly LocalizedButton _inviteButton = ButtonFactory.CreateSecondaryButton(TextKeys.Room.InvitePlayersButton);
        private readonly LocalizedButton _leaveButton = ButtonFactory.CreateDestructiveButton(TextKeys.Room.LeaveButton);
        private readonly LocalizedButton _startMatchButton = ButtonFactory.CreatePrimaryButton(TextKeys.Room.StartMatchButton);
        private readonly ChatSection _chatSection;
        private readonly AvatarViewSet _avatarViews;

        private Room? _shownRoom;
        private TimeSpan? _codeCopiedUntil;

        internal RoomScreen(RoomFlow roomFlow, ChatFlow chatFlow, AvatarCache avatarCache)
            : base(TextKeys.Room.HeaderLabel, true)
        {
            _roomFlow = roomFlow;
            _chatSection = new ChatSection(chatFlow, Sizes.RoomSideColumnWidth);
            _avatarViews = new AvatarViewSet(avatarCache, MenuLayout.PlayerAvatarSize);
        }

        internal override bool UsesMenuLook => true;

        internal override bool ShowsAccount => false;

        internal void ShowNotice(string noticeKey)
        {
            _noticeBox.ShowTitle(noticeKey);
        }

        internal override void Open()
        {
            _noticeBox.Hide();
            HideConfirmation();
            _shownRoom = null;
            HideCodeCopied();
            RequestedScreen = _roomFlow.FindRedirect();

            _chatSection.Open();
        }

        internal override void Update(GameTime gameTime)
        {
            Room? currentRoom = _roomFlow.CurrentRoom;
            if ((currentRoom is not null) && !ReferenceEquals(currentRoom, _shownRoom))
            {
                Render(currentRoom);
            }

            RoomOutcome? outcome = _roomFlow.TakeOutcome();
            if (outcome is not null)
            {
                ShowOutcome(outcome);
            }

            FollowCodeCopied(gameTime);
            _chatSection.Update();
            _avatarViews.Refresh();
        }

        protected override Widget Build()
        {
            HeaderLead = _headerLead;
            DecorateRoomSummary();
            DecorateHostOnlyHint();

            VerticalStackPanel page = PanelFactory.CreatePage();
            _hostOnlyHint.Margin = MenuLayout.MessageMargin;
            _noticeBox.Margin = MenuLayout.MessageMargin;
            ConfirmationPlaceholder.Margin = MenuLayout.MessageMargin;
            page.Widgets.Add(_hostOnlyHint);
            page.Widgets.Add(_noticeBox);
            page.Widgets.Add(ConfirmationPlaceholder);

            HorizontalStackPanel columns = BuildColumns();
            page.Widgets.Add(columns);
            StackPanel.SetProportionType(columns, ProportionType.Fill);

            _inviteButton.Click += InviteButtonOnClick;
            _leaveButton.Click += LeaveButtonOnClick;
            _startMatchButton.Click += StartMatchButtonOnClick;

            var menuFrame = new MenuFrame(page, true);
            menuFrame.AddHeaderButton(_leaveButton);
            menuFrame.AddSideAction(_inviteButton);
            menuFrame.SetPrimaryButton(_startMatchButton);
            Panel menuLayout = UseMenuFrame(menuFrame);

            return menuLayout;
        }

        private void DecorateHostOnlyHint()
        {
            _hostOnlyHint.Background = MenuLook.GetTextures().HintPillBrush;
            _hostOnlyHint.Widgets.Add(new LocalizedLabel(TextKeys.Room.HostOnlyHint)
            {
                Font = Fonts.Small,
                TextColor = Theme.Surface,
            });
        }

        private HorizontalStackPanel BuildColumns()
        {
            HorizontalStackPanel columns = PanelFactory.CreateColumns();
            VerticalStackPanel rankingSection = BuildRoomRankingSection();
            columns.Widgets.Add(rankingSection);
            StackPanel.SetProportionType(rankingSection, ProportionType.Fill);

            var chatCard = new Panel
            {
                Padding = MenuLayout.ChatCardPadding,
                Background = MenuLook.GetTextures().CardBrush,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            _chatSection.Root.Background = null;
            chatCard.Widgets.Add(_chatSection.Root);
            columns.Widgets.Add(chatCard);

            return columns;
        }

        private void Render(Room room)
        {
            _shownRoom = room;
            _avatarViews.Clear();
            bool isViewerHost = room.HostMemberId == room.ViewerMemberId;
            _hostOnlyHint.Visible = !isViewerHost;
            ShowRoomActions(room, isViewerHost);
            RenderHeaderLead(room, isViewerHost);
            ShowRanking(room);
        }

        private void RenderHeaderLead(Room room, bool isViewerHost)
        {
            _headerLead.Widgets.Clear();
            foreach (RoomMember member in room.Members)
            {
                bool canBeKicked = isViewerHost && (member.MemberId != room.ViewerMemberId);
                _headerLead.Widgets.Add(BuildPlayerChip(room, member, canBeKicked));
            }

            for (var freeSeat = room.Members.Count; freeSeat < room.MaxPlayers; freeSeat++)
            {
                _headerLead.Widgets.Add(BuildFreeSeat());
            }

            ShowRoomSummary(room);
            _headerLead.Widgets.Add(_roomSummary);
        }

        private static Panel BuildFreeSeat()
        {
            var freeSeat = new Panel
            {
                Width = MenuLayout.PlayerChipWidth,
                Height = MenuLayout.PlayerChipHeight,
                Margin = MenuLayout.PlayerChipMargin,
                Background = MenuLook.GetTextures().FreeSeatBrush,
                VerticalAlignment = VerticalAlignment.Center,
            };

            return freeSeat;
        }

        private void DecorateRoomSummary()
        {
            _codeLabel.Font = Fonts.Heading;
            _codeLabel.TextColor = Theme.Ink;
            _codeCopiedLabel.Font = Fonts.Small;
            _codeCopiedLabel.TextColor = Theme.MintInk;
            ApplyMutedLook(_visibilityLabel);
            ApplyMutedLook(_occupancyLabel);
            ApplyMutedLook(_activeCountLabel);
            _roomDetails.Widgets.Add(_visibilityLabel);
            _roomDetails.Widgets.Add(_occupancyLabel);
            _roomDetails.Widgets.Add(_activeCountLabel);

            HorizontalStackPanel summaryRow = PanelFactory.CreateButtonRow();
            summaryRow.Widgets.Add(_codeLabel);
            summaryRow.Widgets.Add(_roomDetails);
            summaryRow.Widgets.Add(_codeCopiedLabel);

            VolumeTextures volumeTextures = MenuLook.GetTextures();
            _roomSummary.Content = summaryRow;
            _roomSummary.Height = MenuLayout.PlayerChipHeight;
            _roomSummary.Margin = MenuLayout.PlayerChipMargin;
            _roomSummary.Padding = MenuLayout.TitleCardPadding;
            _roomSummary.Background = volumeTextures.CardBrush;
            _roomSummary.OverBackground = volumeTextures.HoveredPillBrush;
            _roomSummary.PressedBackground = volumeTextures.ActivePillBrush;
            _roomSummary.VerticalAlignment = VerticalAlignment.Center;
            _roomSummary.Click += RoomSummaryOnClick;
        }

        private void ShowRoomSummary(Room room)
        {
            _codeLabel.Text = room.Code;
            _visibilityLabel.TextKey = room.Visibility == RoomVisibility.Public ? TextKeys.Room.PublicBadge : TextKeys.Room.PrivateBadge;
            _occupancyLabel.TextArguments = new string[] { DisplayFormats.FormatInteger(room.Members.Count), DisplayFormats.FormatInteger(room.MaxPlayers) };
            int activeMemberCount = room.Members.FindAll(IsActiveMember).Count;
            _activeCountLabel.TextArguments = new string[] { DisplayFormats.FormatInteger(activeMemberCount) };
            _activeCountLabel.Visible = activeMemberCount != room.Members.Count;
        }

        private void ShowCodeCopied()
        {
            _codeCopiedUntil = null;
            _roomDetails.Visible = false;
            _codeCopiedLabel.Visible = true;
        }

        private void HideCodeCopied()
        {
            _codeCopiedUntil = null;
            _roomDetails.Visible = true;
            _codeCopiedLabel.Visible = false;
        }

        private void FollowCodeCopied(GameTime gameTime)
        {
            if (_codeCopiedLabel.Visible)
            {
                _codeCopiedUntil ??= gameTime.TotalGameTime + _codeCopiedDuration;
                if (gameTime.TotalGameTime >= _codeCopiedUntil)
                {
                    HideCodeCopied();
                }
            }
        }

        private void ShowRoomActions(Room room, bool isViewerHost)
        {
            bool isWaiting = room.State != RoomState.InMatch;
            _inviteButton.Visible = _roomFlow.HasAccount && isWaiting;
            _leaveButton.Visible = isWaiting;
            _startMatchButton.Visible = isViewerHost;
            _startMatchButton.Enabled = room.CanViewerStartMatch;
        }

        private static bool IsActiveMember(RoomMember member)
        {
            bool isActive = member.IsActive;

            return isActive;
        }

        private Panel BuildPlayerChip(Room room, RoomMember member, bool canBeKicked)
        {
            bool isViewer = member.MemberId == room.ViewerMemberId;
            var seatDot = new Label
            {
                Text = DisplaySymbols.ConnectionDot,
                Font = Fonts.Label,
                TextColor = SeatColors.ColorFor(member.Color),
                VerticalAlignment = VerticalAlignment.Center,
            };
            var nameRow = new HorizontalStackPanel { Spacing = MenuLayout.AccountStatusSpacing };
            nameRow.Widgets.Add(seatDot);
            nameRow.Widgets.Add(LabelFactory.CreatePlayerNameLabel(member.DisplayName, Theme.Ink));

            var nameColumn = new VerticalStackPanel
            {
                Spacing = MenuLayout.AccountNameSpacing,
                VerticalAlignment = VerticalAlignment.Center,
            };
            nameColumn.Widgets.Add(nameRow);
            nameColumn.Widgets.Add(BuildMemberTags(room, member, isViewer));

            var identityRow = new HorizontalStackPanel
            {
                Spacing = MenuLayout.HeaderActionSpacing,
                VerticalAlignment = VerticalAlignment.Center,
            };
            string? avatarReference = isViewer ? _roomFlow.ViewerAvatarReference : member.AvatarReference;
            identityRow.Widgets.Add(_avatarViews.Create(avatarReference).Root);
            identityRow.Widgets.Add(nameColumn);

            VolumeTextures volumeTextures = MenuLook.GetTextures();
            var playerChip = new Button
            {
                Content = identityRow,
                Width = MenuLayout.PlayerChipWidth,
                Height = MenuLayout.PlayerChipHeight,
                Padding = MenuLayout.PlayerChipPadding,
                Margin = MenuLayout.PlayerChipMargin,
                Background = isViewer ? volumeTextures.ActivePillBrush : volumeTextures.CardBrush,
                OverBackground = isViewer ? volumeTextures.HoveredPillBrush : volumeTextures.CardBrush,
                PressedBackground = isViewer ? volumeTextures.HoveredPillBrush : volumeTextures.CardBrush,
            };
            if (isViewer)
            {
                playerChip.Click += PlayerChipOnClick;
            }

            var chipSlot = new Panel { VerticalAlignment = VerticalAlignment.Center };
            chipSlot.Widgets.Add(playerChip);
            if (canBeKicked)
            {
                chipSlot.Widgets.Add(BuildKickButton(member));
            }

            return chipSlot;
        }

        private LocalizedSymbolButton BuildKickButton(RoomMember member)
        {
            var removeMark = new Label
            {
                Text = DisplaySymbols.RemoveMark,
                Font = Fonts.Label,
                TextColor = Theme.SoftInk,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var kickButton = new LocalizedSymbolButton(removeMark, TextKeys.Room.RemovePlayerToolTip)
            {
                Width = MenuLayout.KickButtonSize,
                Height = MenuLayout.KickButtonSize,
                Background = MenuLook.GetTextures().CircleBrush,
                OverBackground = MenuLook.GetTextures().CircleBrush,
                PressedBackground = MenuLook.GetTextures().CircleBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
            };
            kickButton.Click += (clickedButton, clickArguments) => AskKickConfirmation(member);

            return kickButton;
        }

        private static HorizontalStackPanel BuildMemberTags(Room room, RoomMember member, bool isViewer)
        {
            var tagKeys = new List<string>();
            if (isViewer)
            {
                tagKeys.Add(TextKeys.Common.YouTag);
            }

            if (member.MemberId == room.HostMemberId)
            {
                tagKeys.Add(TextKeys.Room.HostBadge);
            }

            if (member.IsGuest)
            {
                tagKeys.Add(TextKeys.Room.GuestBadge);
            }

            if (!member.IsActive)
            {
                tagKeys.Add(TextKeys.Room.DisconnectedStatus);
            }

            var memberTags = new HorizontalStackPanel { Spacing = MenuLayout.AccountStatusSpacing };
            foreach (string tagKey in tagKeys)
            {
                if (memberTags.Widgets.Count > 0)
                {
                    memberTags.Widgets.Add(CreateTagSeparator());
                }

                memberTags.Widgets.Add(LabelFactory.CreateTag(tagKey, Theme.SoftInk));
            }

            return memberTags;
        }

        private static Label CreateTagSeparator()
        {
            var tagSeparator = new Label
            {
                Text = DisplaySymbols.InlineSeparator,
                Font = Fonts.Label,
                TextColor = Theme.SoftInk,
            };

            return tagSeparator;
        }

        private VerticalStackPanel BuildRoomRankingSection()
        {
            VerticalStackPanel rankingSection = PanelFactory.CreateCard(Sizes.RoomSideColumnWidth);
            rankingSection.Width = null;
            rankingSection.HorizontalAlignment = HorizontalAlignment.Stretch;
            rankingSection.VerticalAlignment = VerticalAlignment.Stretch;
            rankingSection.Widgets.Add(LabelFactory.CreateTitle(TextKeys.Room.RoomRankingTitle));
            rankingSection.Widgets.Add(_rankingPlaceholder);
            StackPanel.SetProportionType(_rankingPlaceholder, ProportionType.Fill);

            return rankingSection;
        }

        private void ShowRanking(Room room)
        {
            _rankingPlaceholder.Widgets.Clear();
            if (room.Ranking.Count == 0)
            {
                _rankingPlaceholder.Widgets.Add(CreateEmptyRankingState());
            }
            else
            {
                int? stretchedTableWidth = null;
                var rankingTable = new RankingTableView(stretchedTableWidth, Sizes.RoomRankingRankColumnWidth, _rankingStatisticColumns, CreateRankingRows(room));
                rankingTable.Root.VerticalAlignment = VerticalAlignment.Top;
                _rankingPlaceholder.Widgets.Add(rankingTable.Root);
            }
        }

        private static VerticalStackPanel CreateEmptyRankingState()
        {
            var rankingMark = new Label
            {
                Text = DisplaySymbols.RankingMark,
                Font = Fonts.Heading,
                TextColor = Theme.MintInk,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var markCircle = new Panel
            {
                Width = MenuLayout.MenuCardIconSize,
                Height = MenuLayout.MenuCardIconSize,
                Background = MenuLook.GetTextures().MenuIconBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            markCircle.Widgets.Add(rankingMark);

            LocalizedLabel emptyRankingTitle = LabelFactory.CreateTitle(TextKeys.Room.EmptyRankingTitle);
            emptyRankingTitle.HorizontalAlignment = HorizontalAlignment.Center;

            var emptyRankingState = new VerticalStackPanel
            {
                Spacing = Metrics.FieldSpacing,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            emptyRankingState.Widgets.Add(markCircle);
            emptyRankingState.Widgets.Add(emptyRankingTitle);

            return emptyRankingState;
        }

        private static List<RankingRow> CreateRankingRows(Room room)
        {
            var rankingRows = new List<RankingRow>();
            for (var i = 0; i < room.Ranking.Count; i++)
            {
                RoomRankingEntry entry = room.Ranking[i];
                bool isViewer = entry.MemberId == room.ViewerMemberId;
                rankingRows.Add(new RankingRow(i + 1, entry.DisplayName, isViewer, entry.Color, new int[] { entry.Points, entry.Wins }));
            }

            return rankingRows;
        }

        private static void ApplyMutedLook(LocalizedLabel mutedLabel)
        {
            mutedLabel.Font = Fonts.Small;
            mutedLabel.TextColor = Theme.SoftInk;
        }

        private void AskKickConfirmation(RoomMember member)
        {
            _noticeBox.Hide();
            NoticeBox question = ShowConfirmation(TextKeys.Alerts.RemovePlayerTitle, TextKeys.Alerts.RemovePlayerBody);
            question.SetTitleArguments(new string[] { member.DisplayName });

            LocalizedButton kickConfirmButton = ButtonFactory.CreateDestructiveButton(TextKeys.Alerts.RemoveConfirmButton);
            kickConfirmButton.Click += (clickedButton, clickArguments) => StartKick(member.MemberId);
            LocalizedButton cancelButton = ButtonFactory.CreateSecondaryButton(TextKeys.Common.CancelButton);
            cancelButton.Click += CancelButtonOnClick;
            AddConfirmationButtons(kickConfirmButton, cancelButton);
        }

        private void AskLeaveConfirmation()
        {
            _noticeBox.Hide();
            ShowConfirmation(TextKeys.Alerts.LeaveRoomTitle, TextKeys.Alerts.LeaveRoomBody);

            LocalizedButton leaveConfirmButton = ButtonFactory.CreateDestructiveButton(TextKeys.Alerts.LeaveConfirmButton);
            leaveConfirmButton.Click += LeaveConfirmButtonOnClick;
            LocalizedButton stayButton = ButtonFactory.CreateSecondaryButton(TextKeys.Alerts.StayButton);
            stayButton.Click += StayButtonOnClick;
            AddConfirmationButtons(leaveConfirmButton, stayButton);
        }

        private void StartLeave()
        {
            HideConfirmation();
            _roomFlow.Leave();
        }

        private void StartKick(int targetMemberId)
        {
            HideConfirmation();
            _roomFlow.Kick(targetMemberId);
        }

        private void ShowOutcome(RoomOutcome outcome)
        {
            if (outcome.Notice is Notice notice)
            {
                DisplayNotice(_noticeBox, notice);
            }

            if (outcome.BannedPlayer is StartMatchResult bannedResult)
            {
                ShowBannedPlayer(bannedResult);
            }

            if (outcome.NextScreen is ScreenId nextScreen)
            {
                RequestedScreen = nextScreen;
            }
        }

        private void ShowBannedPlayer(StartMatchResult bannedResult)
        {
            if (bannedResult.IsBanPermanent)
            {
                _noticeBox.ShowMessage(TextKeys.Alerts.SuspensionTitle, TextKeys.Room.PlayerPermanentlyBannedNotice, new string[] { bannedResult.BannedDisplayName });
            }
            else
            {
                _noticeBox.ShowMessage(TextKeys.Alerts.SuspensionTitle, TextKeys.Room.PlayerBannedNotice, new string[] { bannedResult.BannedDisplayName, DisplayFormats.FormatRemainingTime(bannedResult.BanTimeLeft) });
            }
        }

        private void StartMatchButtonOnClick(object sender, MyraEventArgs e)
        {
            _noticeBox.Hide();
            _roomFlow.StartMatch();
        }

        private void RoomSummaryOnClick(object sender, MyraEventArgs e)
        {
            if (_shownRoom is not null)
            {
                TextCopy.Clipboard.SetText(_shownRoom.Code);
                ShowCodeCopied();
            }
        }

        private void InviteButtonOnClick(object sender, MyraEventArgs e)
        {
            RequestedScreen = ScreenId.InvitePlayers;
        }

        private void LeaveButtonOnClick(object sender, MyraEventArgs e)
        {
            if (_roomFlow.NeedsLeaveConfirmation)
            {
                AskLeaveConfirmation();
            }
            else
            {
                StartLeave();
            }
        }

        private void LeaveConfirmButtonOnClick(object sender, MyraEventArgs e)
        {
            StartLeave();
        }

        private void StayButtonOnClick(object sender, MyraEventArgs e)
        {
            HideConfirmation();
        }

        private void CancelButtonOnClick(object sender, MyraEventArgs e)
        {
            HideConfirmation();
        }

        private void PlayerChipOnClick(object sender, MyraEventArgs e)
        {
            RequestedScreen = ScreenId.Profile;
        }
    }
}

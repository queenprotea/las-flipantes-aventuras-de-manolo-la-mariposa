using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Game.Contracts;
using Game.Match;
using Game.Persistence;

using log4net;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Game.Services
{
    public sealed class RoomService : IRoomService
    {
        private const int MostCodeDraws = 10;
        private const string PublicVisibilityCode = "public";
        private const string PrivateVisibilityCode = "private";
        private const string RoomCreatedMessage = "Room {0} created by player {1}.";
        private const string NoFreeCodeMessage = "No free room code was found after {0} draws.";
        private const string CreationFailedMessage = "The database could not be used while player {0} created a room.";
        private const string JoinFailedMessage = "The database could not be used while player {0} joined room {1}.";
        private const string MemberJoinedMessage = "Player {0} joined room {1}.";
        private const string MemberLeftMessage = "Player {0} left room {1}.";
        private const string MemberKickedMessage = "Player {0} was removed from room {1} by its host.";
        private const string MemberTimedOutMessage = "Player {0} lost their seat in room {1} after being inactive.";
        private const string RoomClosedMessage = "Room {0} closed because nobody was left.";
        private const string RoomCloseUnrecordedMessage = "Room {0} closed because nobody was left, but it is not open in the database, so its closing was not recorded.";
        private const string CloseFailedMessage = "Room {0} could not be closed in the database; the next start up closes it.";
        private const string RoomRestoredMessage = "Room {0} was opened again with code {1} for a match left in progress by the previous run.";
        private const string RoomNotRestoredMessage = "The room with code {0} of a match left in progress could not be opened again; that match has no chat.";
        private const string AvatarLoadFailedMessage = "The avatar of player {0} could not be read after joining room {1}; the room shows the default avatar.";
        private const string InvitationKeptMessage = "The invitation of player {0} to room {1} could not be deleted after they joined it; it stays pending until the room closes.";

        private static readonly ILog _log = LogManager.GetLogger(typeof(RoomService));

        private readonly Lock _avatarLoadsLock = new Lock();
        private readonly List<Task> _avatarLoads = new List<Task>();

        private readonly RoomRegistry _roomRegistry;
        private readonly SessionRegistry _sessionRegistry;
        private readonly IRoomRecordRepository _roomRecordRepository;
        private readonly ISanctionRepository _sanctionRepository;
        private readonly IPlayerRepository _playerRepository;
        private readonly IRoomInvitationRepository _roomInvitationRepository;
        private readonly TimeProvider _timeProvider;

        public RoomService(RoomRegistry roomRegistry, SessionRegistry sessionRegistry, IRoomRecordRepository roomRecordRepository, ISanctionRepository sanctionRepository, IPlayerRepository playerRepository, IRoomInvitationRepository roomInvitationRepository, TimeProvider timeProvider)
        {
            _roomRegistry = roomRegistry;
            _sessionRegistry = sessionRegistry;
            _roomRecordRepository = roomRecordRepository;
            _sanctionRepository = sanctionRepository;
            _playerRepository = playerRepository;
            _roomInvitationRepository = roomInvitationRepository;
            _timeProvider = timeProvider;
            _sessionRegistry.SessionLost += SessionRegistryOnSessionLost;
        }

        public async Task<CreateRoomResult> CreateRoomAsync(RoomVisibility visibility)
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            CreateRoomResult creation;
            if (caller is null)
            {
                creation = new CreateRoomResult { Status = CreateRoomStatus.NotIdentified };
            }
            else if (!Enum.IsDefined(visibility))
            {
                creation = new CreateRoomResult { Status = CreateRoomStatus.InvalidVisibility };
            }
            else
            {
                creation = await CreateForAsync(caller.Owner, visibility);
            }

            return creation;
        }

        public RoomListResponse GetRooms()
        {
            List<RoomSummary> publicRooms = _roomRegistry.ListRooms()
                .Where(IsListed)
                .Select(BuildRoomSummary)
                .ToList();
            var roomResponse = new RoomListResponse { Rooms = publicRooms };

            return roomResponse;
        }

        public RoomListResponse FindRoom(string roomCode)
        {
            string? normalizedCode = RoomCodeAlphabet.Normalize(roomCode);
            LiveRoom? foundRoom = normalizedCode is null ? null : _roomRegistry.FindByCode(normalizedCode);
            var roomResponse = new RoomListResponse();
            if (foundRoom is not null)
            {
                roomResponse.Rooms.Add(foundRoom.BuildSummary());
            }

            return roomResponse;
        }

        public async Task<JoinRoomResult> JoinRoomAsync(int roomId)
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            JoinRoomResult joining;
            if (caller is null)
            {
                joining = new JoinRoomResult { Status = JoinRoomStatus.NotIdentified };
            }
            else
            {
                joining = await JoinForAsync(caller.Owner, roomId);
            }

            return joining;
        }

        public async Task<LeaveRoomResult> LeaveRoomAsync()
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            LeaveRoomResult leaveResult = caller is null ? LeaveRoomResult.NotInRoom : await LeaveRoomOfOwnerAsync(caller.Owner.OwnerId);

            return leaveResult;
        }

        public RoomLookupResponse GetCurrentRoom()
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            Room? currentRoom = caller is null ? null : FindViewFor(caller.Owner.OwnerId);
            var lookup = new RoomLookupResponse
            {
                Status = currentRoom is null ? RoomLookupStatus.NotInRoom : RoomLookupStatus.InRoom,
                Room = currentRoom,
            };

            return lookup;
        }

        public KickMemberResult KickMember(int targetMemberId)
        {
            PlayerSession? caller = _sessionRegistry.FindCaller();
            LiveRoom? room = caller is null ? null : _roomRegistry.FindRoomOf(caller.Owner.OwnerId);
            KickMemberResult kickResult = KickMemberResult.NotInRoom;
            if ((caller is not null) && (room is not null))
            {
                RoomKick kick = room.Kick(caller.Owner.OwnerId, targetMemberId);
                FollowKick(room, kick);
                kickResult = kick.Result;
            }

            return kickResult;
        }

        internal async Task RestoreRoomsAsync(IReadOnlyList<InterruptedRoom> interruptedRooms)
        {
            foreach (InterruptedRoom interruptedRoom in interruptedRooms.Where(interruptedRoom => interruptedRoom.Entrants.Count > 0))
            {
                try
                {
                    await RestoreRoomAsync(interruptedRoom);
                }
                catch (NpgsqlException exception)
                {
                    _log.Error(string.Format(CultureInfo.InvariantCulture, RoomNotRestoredMessage, interruptedRoom.RoomCode), exception);
                }
                catch (DbUpdateException exception)
                {
                    _log.Error(string.Format(CultureInfo.InvariantCulture, RoomNotRestoredMessage, interruptedRoom.RoomCode), exception);
                }
            }
        }

        internal Room? Reattach(int ownerId)
        {
            LiveRoom? room = _roomRegistry.FindRoomOf(ownerId);
            if ((room is not null) && room.MarkActive(ownerId))
            {
                NotifyMembers(room, RoomChangeReason.MemberReturned, ownerId);
            }

            Room? currentRoom = room?.BuildViewFor(ownerId);

            return currentRoom;
        }

        internal bool HasMatchInProgress(int ownerId)
        {
            bool isInMatch = _roomRegistry.FindRoomOf(ownerId)?.HasMatchInProgress() ?? false;

            return isInMatch;
        }

        internal void ApplyProfile(int ownerId, string username, string? avatarReference)
        {
            LiveRoom? room = _roomRegistry.FindRoomOf(ownerId);
            if ((room is not null) && room.ApplyProfile(ownerId, username, avatarReference))
            {
                NotifyMembers(room, RoomChangeReason.MemberProfileChanged, null);
            }
        }

        internal async Task<LeaveRoomResult> LeaveRoomOfOwnerAsync(int ownerId)
        {
            LiveRoom? room = _roomRegistry.FindRoomOf(ownerId);
            LeaveRoomResult leaveResult = LeaveRoomResult.NotInRoom;
            if (room is null)
            {
                return leaveResult;
            }

            RoomDeparture? roomDeparture = room.RemoveUnlessInMatch(ownerId);
            if (roomDeparture is RoomDeparture completedDeparture)
            {
                _roomRegistry.ForgetMembership(ownerId);
                _log.InfoFormat(CultureInfo.InvariantCulture, MemberLeftMessage, ownerId, room.RoomId);
                await FollowDepartureAsync(room, completedDeparture, RoomChangeReason.MemberLeft);
                leaveResult = completedDeparture.WasMember ? LeaveRoomResult.Left : LeaveRoomResult.NotInRoom;
            }
            else
            {
                leaveResult = LeaveRoomResult.RoomInMatch;
            }

            return leaveResult;
        }

        internal async Task LeaveForClosedSessionAsync(int ownerId)
        {
            LeaveRoomResult leaveResult = await LeaveRoomOfOwnerAsync(ownerId);
            if (leaveResult == LeaveRoomResult.RoomInMatch)
            {
                MarkMemberInactive(ownerId);
            }
        }

        internal async Task<Sanction?> FindBanInForceAsync(int ownerId, bool isGuest)
        {
            Sanction? banInForce = null;
            if (!isGuest)
            {
                banInForce = await _sanctionRepository.FindInForceAsync(ownerId, ReadNow());
            }

            return banInForce;
        }

        internal async Task<JoinRoomResult> JoinForAsync(SessionOwner owner, int roomId)
        {
            JoinRoomResult joining;
            try
            {
                Sanction? banInForce = await FindBanInForceAsync(owner.OwnerId, owner.IsGuest);
                if (banInForce is null)
                {
                    joining = Seat(owner, roomId);
                }
                else
                {
                    joining = new JoinRoomResult
                    {
                        Status = JoinRoomStatus.Banned,
                        BanEndsAt = banInForce.EndsAt,
                    };
                }
            }
            catch (NpgsqlException exception)
            {
                _log.Error(string.Format(CultureInfo.InvariantCulture, JoinFailedMessage, owner.OwnerId, roomId), exception);
                joining = new JoinRoomResult { Status = JoinRoomStatus.DatabaseUnavailable };
            }

            if ((joining.Status == JoinRoomStatus.Joined) && !owner.IsGuest)
            {
                await ForgetInvitationAsync(owner.OwnerId, roomId);
            }

            return joining;
        }

        internal async Task RemoveExpiredMembersAsync(TimeSpan inactivityLimit)
        {
            DateTime limitAt = ReadNow() - inactivityLimit;
            foreach (LiveRoom room in _roomRegistry.ListRooms())
            {
                await ExpireMembersOfAsync(room, limitAt);
            }
        }

        internal void NotifyMembers(LiveRoom room, RoomChangeReason changeReason, int? excludedOwnerId)
        {
            foreach (RoomRecipientView recipientView in room.BuildViewsForMembers())
            {
                if (recipientView.OwnerId == excludedOwnerId)
                {
                    continue;
                }

                _sessionRegistry.Deliver(recipientView.OwnerId, new RoomChangeNotice(changeReason, recipientView.View));
            }
        }

        private static bool IsListed(LiveRoom room)
        {
            bool isListed = room.IsPublic;

            return isListed;
        }

        private static RoomSummary BuildRoomSummary(LiveRoom room)
        {
            RoomSummary summary = room.BuildSummary();

            return summary;
        }

        private static string TranslateVisibility(RoomVisibility visibility)
        {
            string visibilityCode = visibility switch
            {
                RoomVisibility.Public => PublicVisibilityCode,
                RoomVisibility.Private => PrivateVisibilityCode,
                _ => throw new ArgumentOutOfRangeException(nameof(visibility)),
            };

            return visibilityCode;
        }

        private async Task<CreateRoomResult> CreateForAsync(SessionOwner owner, RoomVisibility visibility)
        {
            CreateRoomResult creation;
            try
            {
                Sanction? banInForce = await FindBanInForceAsync(owner.OwnerId, owner.IsGuest);
                if (banInForce is null)
                {
                    creation = await OpenRoomAsync(owner, visibility);
                }
                else
                {
                    creation = new CreateRoomResult
                    {
                        Status = CreateRoomStatus.Banned,
                        BanEndsAt = banInForce.EndsAt,
                    };
                }
            }
            catch (NpgsqlException exception)
            {
                creation = LogCreationFailure(owner, exception);
            }
            catch (DbUpdateException exception)
            {
                creation = LogCreationFailure(owner, exception);
            }

            return creation;
        }

        private static CreateRoomResult LogCreationFailure(SessionOwner owner, Exception exception)
        {
            _log.Error(string.Format(CultureInfo.InvariantCulture, CreationFailedMessage, owner.OwnerId), exception);
            var failedCreation = new CreateRoomResult { Status = CreateRoomStatus.DatabaseUnavailable };

            return failedCreation;
        }

        private async Task<CreateRoomResult> OpenRoomAsync(SessionOwner owner, RoomVisibility visibility)
        {
            CreateRoomResult creation;
            if (!_roomRegistry.Reserve(owner.OwnerId))
            {
                creation = new CreateRoomResult { Status = CreateRoomStatus.AlreadyInRoom };
            }
            else
            {
                try
                {
                    creation = await StoreAndSeatHostAsync(owner, visibility);
                }
                finally
                {
                    _roomRegistry.Release(owner.OwnerId);
                }
            }

            return creation;
        }

        private async Task<CreateRoomResult> StoreAndSeatHostAsync(SessionOwner owner, RoomVisibility visibility)
        {
            string roomCode = string.Empty;
            int? roomId = null;
            int drawCount = 0;
            while ((roomId is null) && (drawCount < MostCodeDraws))
            {
                drawCount++;
                roomCode = RoomCodeAlphabet.Draw();
                roomId = await StoreIfCodeIsFreeAsync(roomCode, visibility);
            }

            CreateRoomResult creation;
            if (roomId is null)
            {
                _log.WarnFormat(CultureInfo.InvariantCulture, NoFreeCodeMessage, MostCodeDraws);
                creation = new CreateRoomResult { Status = CreateRoomStatus.DatabaseUnavailable };
            }
            else
            {
                creation = SeatHost(owner, new LiveRoom(roomId.Value, roomCode, visibility));
            }

            return creation;
        }

        private async Task<int?> StoreIfCodeIsFreeAsync(string roomCode, RoomVisibility visibility)
        {
            if (_roomRegistry.FindByCode(roomCode) is not null)
            {
                return null;
            }

            int? roomId = await _roomRecordRepository.CreateAsync(roomCode, TranslateVisibility(visibility));

            return roomId;
        }

        private async Task RestoreRoomAsync(InterruptedRoom interruptedRoom)
        {
            bool isCodeInUse = _roomRegistry.FindByCode(interruptedRoom.RoomCode) is not null;
            int? roomId = isCodeInUse ? null : await _roomRecordRepository.CreateAsync(interruptedRoom.RoomCode, PrivateVisibilityCode);
            if (roomId is null)
            {
                _log.WarnFormat(CultureInfo.InvariantCulture, RoomNotRestoredMessage, interruptedRoom.RoomCode);
                return;
            }

            var room = new LiveRoom(roomId.Value, interruptedRoom.RoomCode, RoomVisibility.Private);
            IReadOnlyList<SessionOwner> seatedOwners = room.SeatForResumedMatch(interruptedRoom.Entrants, ReadNow());
            _roomRegistry.AddRoom(room, seatedOwners[0].OwnerId);
            foreach (SessionOwner seatedOwner in seatedOwners)
            {
                _roomRegistry.RecordMembership(seatedOwner.OwnerId, room);
                StartAvatarLoad(room, seatedOwner);
            }

            _log.InfoFormat(CultureInfo.InvariantCulture, RoomRestoredMessage, room.RoomId, room.Code);
        }

        private CreateRoomResult SeatHost(SessionOwner owner, LiveRoom room)
        {
            room.Admit(owner);
            _roomRegistry.AddRoom(room, owner.OwnerId);
            _log.InfoFormat(CultureInfo.InvariantCulture, RoomCreatedMessage, room.RoomId, owner.OwnerId);
            StartAvatarLoad(room, owner);
            var creation = new CreateRoomResult
            {
                Status = CreateRoomStatus.Created,
                Room = room.BuildViewFor(owner.OwnerId),
            };

            return creation;
        }

        private JoinRoomResult Seat(SessionOwner owner, int roomId)
        {
            if (!_roomRegistry.Reserve(owner.OwnerId))
            {
                var alreadyInRoom = new JoinRoomResult { Status = JoinRoomStatus.AlreadyInRoom };
                return alreadyInRoom;
            }

            LiveRoom? room = _roomRegistry.FindById(roomId);
            JoinRoomStatus admission = room is null ? JoinRoomStatus.RoomNotFound : room.Admit(owner);
            var joining = new JoinRoomResult { Status = admission };
            if ((admission == JoinRoomStatus.Joined) && (room is not null))
            {
                _roomRegistry.RecordMembership(owner.OwnerId, room);
                _log.InfoFormat(CultureInfo.InvariantCulture, MemberJoinedMessage, owner.OwnerId, room.RoomId);
                NotifyMembers(room, RoomChangeReason.MemberJoined, owner.OwnerId);
                joining.Room = room.BuildViewFor(owner.OwnerId);
                StartAvatarLoad(room, owner);
            }
            else
            {
                _roomRegistry.Release(owner.OwnerId);
            }

            return joining;
        }

        private async Task ForgetInvitationAsync(int memberId, int roomId)
        {
            try
            {
                await _roomInvitationRepository.DeleteAsync(roomId, memberId);
            }
            catch (NpgsqlException exception)
            {
                string failureMessage = string.Format(CultureInfo.InvariantCulture, InvitationKeptMessage, memberId, roomId);
                _log.Warn(failureMessage, exception);
            }
        }

        private void StartAvatarLoad(LiveRoom room, SessionOwner owner)
        {
            int? memberId = owner.IsGuest ? null : room.FindMemberIdOf(owner.OwnerId);
            if (memberId is not int loadedMemberId)
            {
                return;
            }

            Task avatarLoad = LoadMemberAvatarAsync(room, loadedMemberId, owner.OwnerId);
            lock (_avatarLoadsLock)
            {
                _avatarLoads.RemoveAll(IsFinished);
                _avatarLoads.Add(avatarLoad);
            }
        }

        private static bool IsFinished(Task avatarLoad)
        {
            bool isFinished = avatarLoad.IsCompleted;

            return isFinished;
        }

        private async Task LoadMemberAvatarAsync(LiveRoom room, int memberId, int ownerId)
        {
            string? avatarReference;
            try
            {
                avatarReference = await _playerRepository.FindAvatarReferenceAsync(ownerId);
            }
            catch (NpgsqlException exception)
            {
                _log.Warn(string.Format(CultureInfo.InvariantCulture, AvatarLoadFailedMessage, ownerId, room.RoomId), exception);
                return;
            }

            if ((avatarReference is not null) && room.ApplyLoadedAvatar(memberId, avatarReference, LiveRoomMember.InitialProfileVersion))
            {
                NotifyMembers(room, RoomChangeReason.MemberProfileChanged, null);
            }
        }

        private Room? FindViewFor(int ownerId)
        {
            Room? currentRoom = _roomRegistry.FindRoomOf(ownerId)?.BuildViewFor(ownerId);

            return currentRoom;
        }

        private void FollowKick(LiveRoom room, RoomKick kick)
        {
            if ((kick.KickedOwnerId is not int kickedOwnerId) || (kick.KickedView is null))
            {
                return;
            }

            _roomRegistry.ForgetMembership(kickedOwnerId);
            _log.InfoFormat(CultureInfo.InvariantCulture, MemberKickedMessage, kickedOwnerId, room.RoomId);
            _sessionRegistry.Deliver(kickedOwnerId, new RoomChangeNotice(RoomChangeReason.YouWereKicked, kick.KickedView));
            NotifyMembers(room, RoomChangeReason.MemberKicked, null);
        }

        private async Task ExpireMembersOfAsync(LiveRoom room, DateTime limitAt)
        {
            RoomExpiry expiry = room.RemoveExpired(limitAt);
            foreach (int removedOwnerId in expiry.RemovedOwnerIds)
            {
                _roomRegistry.ForgetMembership(removedOwnerId);
                _log.InfoFormat(CultureInfo.InvariantCulture, MemberTimedOutMessage, removedOwnerId, room.RoomId);
            }

            if (expiry.RemovedOwnerIds.Count > 0)
            {
                var departure = new RoomDeparture(true, expiry.HasHostChanged, expiry.IsRoomEmpty);
                await FollowDepartureAsync(room, departure, RoomChangeReason.MemberTimedOut);
            }
        }

        private async Task FollowDepartureAsync(LiveRoom room, RoomDeparture departure, RoomChangeReason reason)
        {
            if (departure.IsRoomEmpty)
            {
                _roomRegistry.RemoveRoom(room);
                await CloseRecordAsync(room);
            }
            else if (departure.WasMember)
            {
                RoomChangeReason noticeReason = departure.HasHostChanged ? RoomChangeReason.HostChanged : reason;
                NotifyMembers(room, noticeReason, null);
            }
        }

        private async Task CloseRecordAsync(LiveRoom room)
        {
            try
            {
                bool wasClosed = await _roomRecordRepository.CloseAsync(room.RoomId, ReadNow());
                if (wasClosed)
                {
                    _log.InfoFormat(CultureInfo.InvariantCulture, RoomClosedMessage, room.RoomId);
                }
                else
                {
                    _log.WarnFormat(CultureInfo.InvariantCulture, RoomCloseUnrecordedMessage, room.RoomId);
                }
            }
            catch (NpgsqlException exception)
            {
                _log.Error(string.Format(CultureInfo.InvariantCulture, CloseFailedMessage, room.RoomId), exception);
            }
        }

        private void SessionRegistryOnSessionLost(object? sender, SessionOwnerEventArgs e)
        {
            MarkMemberInactive(e.OwnerId);
        }

        private void MarkMemberInactive(int ownerId)
        {
            LiveRoom? room = _roomRegistry.FindRoomOf(ownerId);
            RoomActivityChange activityChange = room?.MarkInactive(ownerId, ReadNow()) ?? new RoomActivityChange(false, false);
            if ((room is not null) && activityChange.HasChanged)
            {
                RoomChangeReason noticeReason = activityChange.HasHostChanged ? RoomChangeReason.HostChanged : RoomChangeReason.MemberWentInactive;
                NotifyMembers(room, noticeReason, ownerId);
            }
        }

        private DateTime ReadNow()
        {
            DateTime readAt = _timeProvider.GetUtcNow().UtcDateTime;

            return readAt;
        }
    }
}

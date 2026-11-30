using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

namespace Game.Persistence.Tests
{
    internal static class SampleRecords
    {
        internal const string AnaUsername = "ana_garcia";
        internal const string BetoUsername = "beto_ruiz";
        internal const string DaniUsername = "dani_lopez";
        internal const string AnaEmail = "ana@torres.mx";
        internal const string BetoEmail = "beto@torres.mx";
        internal const string DaniEmail = "dani@torres.mx";
        internal const string PasswordHash = "$2a$11$hash.de.prueba.que.no.se.revisa.en.estas.pruebas";
        internal const string FirstRoomCode = "K7Q2";
        internal const string SecondRoomCode = "M4X9";
        internal const string PublicVisibility = "public";
        internal const string PrivateVisibility = "private";
        internal const string InGameChannel = "in_game";
        internal const string EmailChannel = "email";
        internal const short TwoPlayers = 2;
        internal const short FirstSeat = 1;
        internal const short SecondSeat = 2;
        internal const int UnknownId = 9999;

        internal static DateTime FarAhead { get; } = new DateTime(2030, 1, 15, 10, 0, 0, DateTimeKind.Utc);

        internal static DateTime LaterFarAhead { get; } = new DateTime(2030, 1, 15, 11, 0, 0, DateTimeKind.Utc);

        internal static Task<int> AddAnaAsync()
        {
            Task<int> adding = AddPlayerAsync(AnaUsername, AnaEmail);

            return adding;
        }

        internal static Task<int> AddBetoAsync()
        {
            Task<int> adding = AddPlayerAsync(BetoUsername, BetoEmail);

            return adding;
        }

        internal static Task<int> AddDaniAsync()
        {
            Task<int> adding = AddPlayerAsync(DaniUsername, DaniEmail);

            return adding;
        }

        internal static async Task<int> AddPlayerAsync(string username, string email)
        {
            var newPlayer = new Player { Username = username, Email = email, PasswordHash = PasswordHash };
            await AddAsync(newPlayer);
            int playerId = newPlayer.PlayerId;

            return playerId;
        }

        internal static async Task<int> AddRoomAsync(string code)
        {
            var newRoom = new RoomRecord { Code = code, Visibility = PublicVisibility };
            await AddAsync(newRoom);
            int roomId = newRoom.RoomId;

            return roomId;
        }

        internal static async Task<int> AddClosedRoomAsync(string code)
        {
            var newRoom = new RoomRecord { Code = code, Visibility = PublicVisibility, ClosedAt = FarAhead };
            await AddAsync(newRoom);
            int roomId = newRoom.RoomId;

            return roomId;
        }

        internal static Task AddInvitationAsync(int roomId, int inviterId, int inviteeId)
        {
            var newInvitation = new RoomInvitationRecord { RoomId = roomId, InviterPlayerId = inviterId, InvitedPlayerId = inviteeId, Channel = InGameChannel };
            Task adding = AddAsync(newInvitation);

            return adding;
        }

        internal static async Task<int> AddMatchInProgressAsync(int roomId)
        {
            var newMatch = new MatchRecord { RoomId = roomId, Status = MatchStatusCodes.InProgress, PlayerCount = TwoPlayers };
            await AddAsync(newMatch);
            int matchId = newMatch.MatchId;

            return matchId;
        }

        internal static async Task<int> AddFinishedMatchAsync(int roomId, DateTime finishedAt)
        {
            var newMatch = new MatchRecord { RoomId = roomId, Status = MatchStatusCodes.Finished, PlayerCount = TwoPlayers, FinishedAt = finishedAt, EndReason = MatchEndReasonCodes.Completed };
            await AddAsync(newMatch);
            int matchId = newMatch.MatchId;

            return matchId;
        }

        internal static Task AddParticipantAsync(int matchId, short seatNumber, int playerId)
        {
            var newParticipant = new MatchParticipant { MatchId = matchId, SeatNumber = seatNumber, PlayerId = playerId };
            Task adding = AddAsync(newParticipant);

            return adding;
        }

        internal static Task AddFriendshipAsync(int requesterId, int addresseeId, string status)
        {
            DateTime? respondedAt = status == FriendshipStatuses.Accepted ? FarAhead : null;
            var newFriendship = new Friendship { RequesterId = requesterId, AddresseeId = addresseeId, Status = status, RespondedAt = respondedAt };
            Task adding = AddAsync(newFriendship);

            return adding;
        }

        internal static Task AddAsync<TRecord>(TRecord newRecord)
            where TRecord : class
        {
            Task adding = StoreAsync(newRecord);

            return adding;
        }

        internal static async Task<Player?> FindPlayerAsync(int playerId)
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            Player? player = await databaseContext.Players.AsNoTracking().SingleOrDefaultAsync(storedPlayer => storedPlayer.PlayerId == playerId);

            return player;
        }

        internal static async Task<List<TRecord>> ListAsync<TRecord>()
            where TRecord : class
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            List<TRecord> records = await databaseContext.Set<TRecord>().AsNoTracking().ToListAsync();

            return records;
        }

        internal static async Task<List<string>> ListUsernamesAsync()
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            List<string> usernames = await databaseContext.Players.Select(storedPlayer => storedPlayer.Username).ToListAsync();

            return usernames;
        }

        internal static async Task<RoomRecord?> FindRoomAsync(int roomId)
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            RoomRecord? room = await databaseContext.RoomRecords.AsNoTracking().SingleOrDefaultAsync(storedRoom => storedRoom.RoomId == roomId);

            return room;
        }

        internal static async Task<MatchRecord?> FindMatchAsync(int matchId)
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            MatchRecord? match = await databaseContext.MatchRecords.AsNoTracking().SingleOrDefaultAsync(storedMatch => storedMatch.MatchId == matchId);

            return match;
        }

        internal static async Task<List<Friendship>> ListFriendshipsAsync()
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            List<Friendship> friendships = await databaseContext.Friendships.AsNoTracking().ToListAsync();

            return friendships;
        }

        internal static async Task<List<RoomInvitationRecord>> ListInvitationsAsync()
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            List<RoomInvitationRecord> invitations = await databaseContext.RoomInvitationRecords.AsNoTracking().ToListAsync();

            return invitations;
        }

        internal static async Task<List<MatchParticipant>> ListParticipantsAsync(int matchId)
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            List<MatchParticipant> participants = await databaseContext.MatchParticipants
                .AsNoTracking()
                .Where(storedParticipant => storedParticipant.MatchId == matchId)
                .OrderBy(storedParticipant => storedParticipant.SeatNumber)
                .ToListAsync();

            return participants;
        }

        internal static async Task<List<MatchState>> ListMatchStatesAsync()
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            List<MatchState> matchStates = await databaseContext.MatchStates.AsNoTracking().ToListAsync();

            return matchStates;
        }

        internal static async Task<PasswordRecovery?> FindRecoveryAsync(int playerId)
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            PasswordRecovery? recovery = await databaseContext.PasswordRecoveries.AsNoTracking().SingleOrDefaultAsync(storedRecovery => storedRecovery.PlayerId == playerId);

            return recovery;
        }

        private static async Task StoreAsync<TRecord>(TRecord newRecord)
            where TRecord : class
        {
            await using TorresDbContext databaseContext = SampleDatabase.ContextFactory.CreateDbContext();
            databaseContext.Add(newRecord);
            await databaseContext.SaveChangesAsync();
        }
    }
}

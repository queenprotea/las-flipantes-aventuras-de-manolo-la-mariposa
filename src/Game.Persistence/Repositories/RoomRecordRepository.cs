using System;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Game.Persistence
{
    public sealed class RoomRecordRepository : IRoomRecordRepository
    {
        internal const string OpenCodeIndex = "ux_room_code_open";

        private readonly IDbContextFactory<TorresDbContext> _contextFactory;

        public RoomRecordRepository(IDbContextFactory<TorresDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<int?> CreateAsync(string code, string visibility)
        {
            await using TorresDbContext databaseContext = await _contextFactory.CreateDbContextAsync();
            var newRoom = new RoomRecord
            {
                Code = code,
                Visibility = visibility,
            };
            databaseContext.RoomRecords.Add(newRoom);
            int? createdRoomId = null;
            try
            {
                await databaseContext.SaveChangesAsync();
                createdRoomId = newRoom.RoomId;
            }
            catch (DbUpdateException exception)
                when (IsOpenCodeViolation(exception))
            {
                createdRoomId = null;
            }

            return createdRoomId;
        }

        public async Task<bool> CloseAsync(int roomId, DateTime closedAt)
        {
            await using TorresDbContext databaseContext = await _contextFactory.CreateDbContextAsync();
            await using IDbContextTransaction closing = await databaseContext.Database.BeginTransactionAsync();

            await databaseContext.RoomInvitationRecords
                .Where(storedInvitation => storedInvitation.RoomId == roomId)
                .ExecuteDeleteAsync();
            int closedCount = await databaseContext.RoomRecords
                .Where(storedRoom => (storedRoom.RoomId == roomId) && !storedRoom.ClosedAt.HasValue)
                .ExecuteUpdateAsync(roomUpdate => roomUpdate.SetProperty(storedRoom => storedRoom.ClosedAt, closedAt));
            await closing.CommitAsync();
            bool wasClosed = closedCount > 0;

            return wasClosed;
        }

        public async Task<int> CloseAllOpenAsync(DateTime closedAt)
        {
            await using TorresDbContext databaseContext = await _contextFactory.CreateDbContextAsync();
            await using IDbContextTransaction closing = await databaseContext.Database.BeginTransactionAsync();

            await databaseContext.RoomInvitationRecords.ExecuteDeleteAsync();
            int closedCount = await databaseContext.RoomRecords
                .Where(storedRoom => !storedRoom.ClosedAt.HasValue)
                .ExecuteUpdateAsync(roomUpdate => roomUpdate.SetProperty(storedRoom => storedRoom.ClosedAt, closedAt));
            await closing.CommitAsync();

            return closedCount;
        }

        internal static bool IsOpenCodeViolation(DbUpdateException exception)
        {
            bool isOpenCodeViolation = DatabaseViolation.IsUniqueViolationOf(exception, OpenCodeIndex);

            return isOpenCodeViolation;
        }
    }
}

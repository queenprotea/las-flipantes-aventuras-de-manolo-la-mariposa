using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class RoomRecordRepositoryTests : IAsyncLifetime
    {
        private const string CodeOutOfFormat = "AB10";
        private const int TwoRooms = 2;

        private readonly RoomRecordRepository _roomRecordRepository = new RoomRecordRepository(SampleDatabase.ContextFactory);

        public Task InitializeAsync()
        {
            Task reset = SampleDatabase.ResetAsync();

            return reset;
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeCode_ReturnsARoomId()
        {
            int? roomId = await _roomRecordRepository.CreateAsync(SampleRecords.FirstRoomCode, SampleRecords.PublicVisibility);

            Assert.NotNull(roomId);
        }

        [Fact]
        public async Task Test_CreateAsync_WithCodeOfOpenRoom_ReturnsNull()
        {
            await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);

            int? roomId = await _roomRecordRepository.CreateAsync(SampleRecords.FirstRoomCode, SampleRecords.PrivateVisibility);

            Assert.Null(roomId);
        }

        [Fact]
        public async Task Test_CreateAsync_WithCodeOfClosedRoom_ReturnsARoomId()
        {
            await SampleRecords.AddClosedRoomAsync(SampleRecords.FirstRoomCode);

            int? roomId = await _roomRecordRepository.CreateAsync(SampleRecords.FirstRoomCode, SampleRecords.PublicVisibility);

            Assert.NotNull(roomId);
        }

        [Fact]
        public async Task Test_CreateAsync_WithCodeOutOfFormat_ThrowsDbUpdateException()
        {
            await Assert.ThrowsAsync<DbUpdateException>(() => _roomRecordRepository.CreateAsync(CodeOutOfFormat, SampleRecords.PublicVisibility));
        }

        [Fact]
        public async Task Test_CloseAsync_OfOpenRoom_SetsClosedAt()
        {
            int roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);

            await _roomRecordRepository.CloseAsync(roomId, SampleRecords.FarAhead);

            RoomRecord? closedRoom = await SampleRecords.FindRoomAsync(roomId);
            Assert.Equal(SampleRecords.FarAhead, closedRoom?.ClosedAt);
        }

        [Fact]
        public async Task Test_CloseAsync_OfClosedRoom_KeepsTheFirstClosing()
        {
            int roomId = await SampleRecords.AddClosedRoomAsync(SampleRecords.FirstRoomCode);

            await _roomRecordRepository.CloseAsync(roomId, SampleRecords.LaterFarAhead);

            RoomRecord? closedRoom = await SampleRecords.FindRoomAsync(roomId);
            Assert.Equal(SampleRecords.FarAhead, closedRoom?.ClosedAt);
        }

        [Fact]
        public async Task Test_CloseAsync_OfRoomWithInvitations_DeletesThem()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            int roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
            await SampleRecords.AddInvitationAsync(roomId, anaId, betoId);

            await _roomRecordRepository.CloseAsync(roomId, SampleRecords.FarAhead);

            List<RoomInvitationRecord> invitations = await SampleRecords.ListInvitationsAsync();
            Assert.Empty(invitations);
        }

        [Fact]
        public async Task Test_CloseAllOpenAsync_WithTwoOpenRooms_ReturnsTwo()
        {
            await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
            await SampleRecords.AddRoomAsync(SampleRecords.SecondRoomCode);

            int closedCount = await _roomRecordRepository.CloseAllOpenAsync(SampleRecords.FarAhead);

            Assert.Equal(TwoRooms, closedCount);
        }

        [Fact]
        public async Task Test_CloseAllOpenAsync_WithOpenRooms_DeletesEveryInvitation()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            int roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
            await SampleRecords.AddInvitationAsync(roomId, anaId, betoId);

            await _roomRecordRepository.CloseAllOpenAsync(SampleRecords.FarAhead);

            List<RoomInvitationRecord> invitations = await SampleRecords.ListInvitationsAsync();
            Assert.Empty(invitations);
        }

        [Fact]
        public async Task Test_CloseAllOpenAsync_WithAClosedRoom_KeepsItsClosing()
        {
            int closedRoomId = await SampleRecords.AddClosedRoomAsync(SampleRecords.FirstRoomCode);
            await SampleRecords.AddRoomAsync(SampleRecords.SecondRoomCode);

            await _roomRecordRepository.CloseAllOpenAsync(SampleRecords.LaterFarAhead);

            RoomRecord? closedRoom = await SampleRecords.FindRoomAsync(closedRoomId);
            Assert.Equal(SampleRecords.FarAhead, closedRoom?.ClosedAt);
        }
    }
}

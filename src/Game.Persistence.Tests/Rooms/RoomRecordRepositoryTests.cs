using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class RoomRecordRepositoryTests
    {
        private const string PrivateVisibility = "private";
        private const string OtherIndex = "ux_otro_indice";

        private static readonly string[] _privateOnly = new string[] { PrivateVisibility };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly RoomRecordRepository _roomRecordRepository;

        public RoomRecordRepositoryTests()
        {
            _roomRecordRepository = new RoomRecordRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeCode_ReturnsTheNewRoomId()
        {
            int? roomId = await _roomRecordRepository.CreateAsync(SampleRecords.FirstRoomCode, PrivateVisibility);

            Assert.NotNull(roomId);
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeCode_StoresTheVisibility()
        {
            await _roomRecordRepository.CreateAsync(SampleRecords.FirstRoomCode, PrivateVisibility);

            List<RoomRecord> storedRooms = await _contextFactory.ListAsync<RoomRecord>();
            Assert.Equal(_privateOnly, storedRooms.Select(storedRoom => storedRoom.Visibility));
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeCode_LeavesTheRoomOpen()
        {
            await _roomRecordRepository.CreateAsync(SampleRecords.FirstRoomCode, PrivateVisibility);

            List<RoomRecord> storedRooms = await _contextFactory.ListAsync<RoomRecord>();
            RoomRecord storedRoom = storedRooms.Single();
            Assert.Null(storedRoom.ClosedAt);
        }

        [Fact]
        public void Test_IsOpenCodeViolation_OfTheOpenCodeIndex_ReturnsTrue()
        {
            DbUpdateException violation = SampleViolations.CreateUniqueViolation(RoomRecordRepository.OpenCodeIndex);

            bool isOpenCodeViolation = RoomRecordRepository.IsOpenCodeViolation(violation);

            Assert.True(isOpenCodeViolation);
        }

        [Fact]
        public void Test_IsOpenCodeViolation_OfAnotherIndex_ReturnsFalse()
        {
            DbUpdateException violation = SampleViolations.CreateUniqueViolation(OtherIndex);

            bool isOpenCodeViolation = RoomRecordRepository.IsOpenCodeViolation(violation);

            Assert.False(isOpenCodeViolation);
        }
    }
}

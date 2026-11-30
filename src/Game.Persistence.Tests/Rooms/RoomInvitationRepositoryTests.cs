using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class RoomInvitationRepositoryTests : IAsyncLifetime
    {
        private const int TwoInvitations = 2;

        private readonly RoomInvitationRepository _invitationRepository = new RoomInvitationRepository(SampleDatabase.ContextFactory);

        private int _anaId;
        private int _betoId;
        private int _roomId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _anaId = await SampleRecords.AddAnaAsync();
            _betoId = await SampleRecords.AddBetoAsync();
            _roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_CreateAsync_ToAPlayer_ReturnsCreated()
        {
            RoomInvitationRecord newInvitation = CreateInvitationFor(_betoId);

            InvitationCreationOutcome creationOutcome = await _invitationRepository.CreateAsync(newInvitation);

            Assert.Equal(InvitationCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_Twice_ReturnsAlreadyPending()
        {
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);
            RoomInvitationRecord newInvitation = CreateInvitationFor(_betoId);

            InvitationCreationOutcome creationOutcome = await _invitationRepository.CreateAsync(newInvitation);

            Assert.Equal(InvitationCreationOutcome.AlreadyPending, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_ToUnknownPlayer_ReturnsPlayerMissing()
        {
            RoomInvitationRecord newInvitation = CreateInvitationFor(SampleRecords.UnknownId);

            InvitationCreationOutcome creationOutcome = await _invitationRepository.CreateAsync(newInvitation);

            Assert.Equal(InvitationCreationOutcome.PlayerMissing, creationOutcome);
        }

        [Fact]
        public async Task Test_ListForInviteeAsync_WithTwoRooms_ListsBoth()
        {
            int secondRoomId = await SampleRecords.AddRoomAsync(SampleRecords.SecondRoomCode);
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);
            await SampleRecords.AddInvitationAsync(secondRoomId, _anaId, _betoId);

            List<RoomInvitationRecord> invitations = await _invitationRepository.ListForInviteeAsync(_betoId);

            Assert.Equal(TwoInvitations, invitations.Count);
        }

        [Fact]
        public async Task Test_ListInviteeIdsAsync_OfRoom_ListsTheInvitees()
        {
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);

            List<int> inviteeIds = await _invitationRepository.ListInviteeIdsAsync(_roomId);

            Assert.Equal(new int[] { _betoId }, inviteeIds);
        }

        [Fact]
        public async Task Test_ExistsAsync_OfStoredInvitation_ReturnsTrue()
        {
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);

            bool exists = await _invitationRepository.ExistsAsync(_roomId, _betoId);

            Assert.True(exists);
        }

        [Fact]
        public async Task Test_ExistsAsync_OfMissingInvitation_ReturnsFalse()
        {
            bool exists = await _invitationRepository.ExistsAsync(_roomId, _betoId);

            Assert.False(exists);
        }

        [Fact]
        public async Task Test_FindChannelAsync_OfStoredInvitation_ReturnsTheChannel()
        {
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);

            string? channel = await _invitationRepository.FindChannelAsync(_roomId, _betoId);

            Assert.Equal(SampleRecords.InGameChannel, channel);
        }

        [Fact]
        public async Task Test_FindChannelAsync_OfMissingInvitation_ReturnsNull()
        {
            string? channel = await _invitationRepository.FindChannelAsync(_roomId, _betoId);

            Assert.Null(channel);
        }

        [Fact]
        public async Task Test_ChangeChannelAsync_ToEmail_StoresEmail()
        {
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);

            await _invitationRepository.ChangeChannelAsync(_roomId, _betoId, SampleRecords.EmailChannel);

            List<RoomInvitationRecord> invitations = await SampleRecords.ListInvitationsAsync();
            Assert.Equal(new string[] { SampleRecords.EmailChannel }, invitations.Select(invitation => invitation.Channel));
        }

        [Fact]
        public async Task Test_ChangeChannelAsync_OfMissingInvitation_StoresNothing()
        {
            await _invitationRepository.ChangeChannelAsync(_roomId, _betoId, SampleRecords.EmailChannel);

            List<RoomInvitationRecord> invitations = await SampleRecords.ListInvitationsAsync();
            Assert.Empty(invitations);
        }

        [Fact]
        public async Task Test_DeleteAsync_OfStoredInvitation_ReturnsTrue()
        {
            await SampleRecords.AddInvitationAsync(_roomId, _anaId, _betoId);

            bool wasDeleted = await _invitationRepository.DeleteAsync(_roomId, _betoId);

            Assert.True(wasDeleted);
        }

        [Fact]
        public async Task Test_DeleteAsync_OfMissingInvitation_ReturnsFalse()
        {
            bool wasDeleted = await _invitationRepository.DeleteAsync(_roomId, _betoId);

            Assert.False(wasDeleted);
        }

        private RoomInvitationRecord CreateInvitationFor(int inviteeId)
        {
            var newInvitation = new RoomInvitationRecord { RoomId = _roomId, InviterPlayerId = _anaId, InvitedPlayerId = inviteeId, Channel = SampleRecords.InGameChannel };

            return newInvitation;
        }
    }
}

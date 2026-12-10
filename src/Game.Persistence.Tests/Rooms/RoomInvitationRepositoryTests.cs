using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class RoomInvitationRepositoryTests
    {
        private const string InvitedForeignKey = "fk_room_invitation_invited";
        private const string InGameChannel = "in_game";
        private const string EmailChannel = "email";

        private static readonly string[] _emailOnly = new string[] { EmailChannel };
        private static readonly string[] _inGameOnly = new string[] { InGameChannel };
        private static readonly int[] _secondRoomThenFirst = new int[] { SampleRecords.SecondRoomId, SampleRecords.FirstRoomId };
        private static readonly int[] _betoAndDaniIds = new int[] { SampleRecords.BetoId, SampleRecords.DaniId };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly RoomInvitationRepository _invitationRepository;

        public RoomInvitationRepositoryTests()
        {
            _invitationRepository = new RoomInvitationRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_CreateAsync_ToAPlayer_ReturnsCreated()
        {
            RoomInvitationRecord newInvitation = CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment);

            InvitationCreationOutcome creationOutcome = await _invitationRepository.CreateAsync(newInvitation);

            Assert.Equal(InvitationCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_ToAPlayer_StoresTheChannel()
        {
            RoomInvitationRecord newInvitation = CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment);

            await _invitationRepository.CreateAsync(newInvitation);

            List<RoomInvitationRecord> storedInvitations = await _contextFactory.ListAsync<RoomInvitationRecord>();
            Assert.Equal(_inGameOnly, storedInvitations.Select(storedInvitation => storedInvitation.Channel));
        }

        [Fact]
        public async Task Test_ListForInviteeAsync_WithTwoRooms_StartsWithTheLatest()
        {
            await _contextFactory.AddAsync(
                CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment),
                CreateInvitation(SampleRecords.SecondRoomId, SampleRecords.BetoId, SampleRecords.SecondMoment));

            List<RoomInvitationRecord> invitations = await _invitationRepository.ListForInviteeAsync(SampleRecords.BetoId);

            Assert.Equal(_secondRoomThenFirst, invitations.Select(invitation => invitation.RoomId));
        }

        [Fact]
        public async Task Test_ListForInviteeAsync_WithInvitationsForOthers_LeavesThemOut()
        {
            await _contextFactory.AddAsync(CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.DaniId, SampleRecords.FirstMoment));

            List<RoomInvitationRecord> invitations = await _invitationRepository.ListForInviteeAsync(SampleRecords.BetoId);

            Assert.Empty(invitations);
        }

        [Fact]
        public async Task Test_ListInviteeIdsAsync_WithInvitationsInTwoRooms_ListsOnlyThoseOfTheRoom()
        {
            await _contextFactory.AddAsync(
                CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment),
                CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.DaniId, SampleRecords.FirstMoment),
                CreateInvitation(SampleRecords.SecondRoomId, SampleRecords.AnaId, SampleRecords.FirstMoment));

            List<int> inviteeIds = await _invitationRepository.ListInviteeIdsAsync(SampleRecords.FirstRoomId);

            Assert.Equal(_betoAndDaniIds, inviteeIds.Order());
        }

        [Fact]
        public async Task Test_ExistsAsync_OfStoredInvitation_ReturnsTrue()
        {
            await _contextFactory.AddAsync(CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment));

            bool exists = await _invitationRepository.ExistsAsync(SampleRecords.FirstRoomId, SampleRecords.BetoId);

            Assert.True(exists);
        }

        [Fact]
        public async Task Test_ExistsAsync_OfInvitationToAnotherRoom_ReturnsFalse()
        {
            await _contextFactory.AddAsync(CreateInvitation(SampleRecords.SecondRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment));

            bool exists = await _invitationRepository.ExistsAsync(SampleRecords.FirstRoomId, SampleRecords.BetoId);

            Assert.False(exists);
        }

        [Fact]
        public async Task Test_FindChannelAsync_OfStoredInvitation_ReturnsTheChannel()
        {
            await _contextFactory.AddAsync(CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment));

            string? channel = await _invitationRepository.FindChannelAsync(SampleRecords.FirstRoomId, SampleRecords.BetoId);

            Assert.Equal(InGameChannel, channel);
        }

        [Fact]
        public async Task Test_FindChannelAsync_OfMissingInvitation_ReturnsNull()
        {
            string? channel = await _invitationRepository.FindChannelAsync(SampleRecords.FirstRoomId, SampleRecords.BetoId);

            Assert.Null(channel);
        }

        [Fact]
        public async Task Test_ChangeChannelAsync_ToEmail_StoresEmail()
        {
            await _contextFactory.AddAsync(CreateInvitation(SampleRecords.FirstRoomId, SampleRecords.BetoId, SampleRecords.FirstMoment));

            await _invitationRepository.ChangeChannelAsync(SampleRecords.FirstRoomId, SampleRecords.BetoId, EmailChannel);

            List<RoomInvitationRecord> storedInvitations = await _contextFactory.ListAsync<RoomInvitationRecord>();
            Assert.Equal(_emailOnly, storedInvitations.Select(storedInvitation => storedInvitation.Channel));
        }

        [Fact]
        public async Task Test_ChangeChannelAsync_OfMissingInvitation_StoresNothing()
        {
            await _invitationRepository.ChangeChannelAsync(SampleRecords.FirstRoomId, SampleRecords.BetoId, EmailChannel);

            List<RoomInvitationRecord> storedInvitations = await _contextFactory.ListAsync<RoomInvitationRecord>();
            Assert.Empty(storedInvitations);
        }

        [Fact]
        public void Test_IsMissingRoomViolation_OfTheRoomForeignKey_ReturnsTrue()
        {
            DbUpdateException violation = SampleViolations.CreateForeignKeyViolationOf(RoomInvitationRepository.RoomForeignKey);

            bool isMissingRoomViolation = RoomInvitationRepository.IsMissingRoomViolation(violation);

            Assert.True(isMissingRoomViolation);
        }

        [Fact]
        public void Test_IsMissingRoomViolation_OfTheInvitedForeignKey_ReturnsFalse()
        {
            DbUpdateException violation = SampleViolations.CreateForeignKeyViolationOf(InvitedForeignKey);

            bool isMissingRoomViolation = RoomInvitationRepository.IsMissingRoomViolation(violation);

            Assert.False(isMissingRoomViolation);
        }

        private static RoomInvitationRecord CreateInvitation(int roomId, int inviteeId, DateTime createdAt)
        {
            var invitation = new RoomInvitationRecord
            {
                RoomId = roomId,
                InviterPlayerId = SampleRecords.AnaId,
                InvitedPlayerId = inviteeId,
                Channel = InGameChannel,
                CreatedAt = createdAt,
            };

            return invitation;
        }
    }
}

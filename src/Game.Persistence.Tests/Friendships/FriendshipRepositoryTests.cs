using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class FriendshipRepositoryTests : IAsyncLifetime
    {
        private const int TwoFriendships = 2;

        private readonly FriendshipRepository _friendshipRepository = new FriendshipRepository(SampleDatabase.ContextFactory);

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
        public async Task Test_CreateRequest_BetweenTwoPlayers_ReturnsCreated()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();

            FriendRequestCreationOutcome creationOutcome = _friendshipRepository.CreateRequest(anaId, betoId);

            Assert.Equal(FriendRequestCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateRequest_BetweenTwoPlayers_StoresItAsPending()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();

            _friendshipRepository.CreateRequest(anaId, betoId);

            List<Friendship> friendships = await SampleRecords.ListFriendshipsAsync();
            Assert.Equal(new string[] { FriendshipStatuses.Pending }, friendships.Select(friendship => friendship.Status));
        }

        [Fact]
        public async Task Test_CreateRequest_Twice_ReturnsPairTaken()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            FriendRequestCreationOutcome creationOutcome = _friendshipRepository.CreateRequest(anaId, betoId);

            Assert.Equal(FriendRequestCreationOutcome.PairTaken, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateRequest_InTheOtherDirection_ReturnsPairTaken()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            FriendRequestCreationOutcome creationOutcome = _friendshipRepository.CreateRequest(betoId, anaId);

            Assert.Equal(FriendRequestCreationOutcome.PairTaken, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateRequest_ToUnknownPlayer_ReturnsPlayerMissing()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            FriendRequestCreationOutcome creationOutcome = _friendshipRepository.CreateRequest(anaId, SampleRecords.UnknownId);

            Assert.Equal(FriendRequestCreationOutcome.PlayerMissing, creationOutcome);
        }

        [Fact]
        public async Task Test_AcceptRequest_OfPendingRequest_ReturnsTrue()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            bool wasAccepted = _friendshipRepository.AcceptRequest(anaId, betoId);

            Assert.True(wasAccepted);
        }

        [Fact]
        public async Task Test_AcceptRequest_OfPendingRequest_MarksItAccepted()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            _friendshipRepository.AcceptRequest(anaId, betoId);

            List<Friendship> friendships = await SampleRecords.ListFriendshipsAsync();
            Assert.Equal(new string[] { FriendshipStatuses.Accepted }, friendships.Select(friendship => friendship.Status));
        }

        [Fact]
        public async Task Test_AcceptRequest_WithoutRequest_ReturnsFalse()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();

            bool wasAccepted = _friendshipRepository.AcceptRequest(anaId, betoId);

            Assert.False(wasAccepted);
        }

        [Fact]
        public async Task Test_DeleteRequest_OfPendingRequest_ReturnsTrue()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            bool wasDeleted = _friendshipRepository.DeleteRequest(anaId, betoId);

            Assert.True(wasDeleted);
        }

        [Fact]
        public async Task Test_DeleteRequest_OfAcceptedFriendship_ReturnsFalse()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Accepted);

            bool wasDeleted = _friendshipRepository.DeleteRequest(anaId, betoId);

            Assert.False(wasDeleted);
        }

        [Fact]
        public async Task Test_DeleteFriendship_InTheOtherDirection_ReturnsTrue()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Accepted);

            bool wasDeleted = _friendshipRepository.DeleteFriendship(betoId, anaId);

            Assert.True(wasDeleted);
        }

        [Fact]
        public async Task Test_DeleteFriendship_OfPendingRequest_ReturnsFalse()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            bool wasDeleted = _friendshipRepository.DeleteFriendship(anaId, betoId);

            Assert.False(wasDeleted);
        }

        [Fact]
        public async Task Test_ListByPlayer_WithSentAndReceived_ListsBoth()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            int daniId = await SampleRecords.AddDaniAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);
            await SampleRecords.AddFriendshipAsync(daniId, anaId, FriendshipStatuses.Accepted);

            List<Friendship> friendships = _friendshipRepository.ListByPlayer(anaId);

            Assert.Equal(TwoFriendships, friendships.Count);
        }

        [Fact]
        public async Task Test_FindBetween_InTheOtherDirection_FindsIt()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Pending);

            Friendship? friendship = _friendshipRepository.FindBetween(betoId, anaId);

            Assert.Equal(anaId, friendship?.RequesterId);
        }

        [Fact]
        public async Task Test_FindBetween_OfStrangers_ReturnsNull()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();

            Friendship? friendship = _friendshipRepository.FindBetween(anaId, betoId);

            Assert.Null(friendship);
        }
    }
}

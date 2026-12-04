using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class FriendshipRepositoryTests
    {
        private const int TwoFriendships = 2;

        private static readonly string[] _pendingOnly = new string[] { FriendshipStatuses.Pending };
        private static readonly string[] _acceptedOnly = new string[] { FriendshipStatuses.Accepted };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly FriendshipRepository _friendshipRepository;

        public FriendshipRepositoryTests()
        {
            _friendshipRepository = new FriendshipRepository(_contextFactory);
        }

        [Fact]
        public void Test_CreateRequest_BetweenTwoPlayers_ReturnsCreated()
        {
            FriendRequestCreationOutcome creationOutcome = _friendshipRepository.CreateRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            Assert.Equal(FriendRequestCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateRequest_BetweenTwoPlayers_StoresItAsPending()
        {
            _friendshipRepository.CreateRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            List<Friendship> friendships = await _contextFactory.ListAsync<Friendship>();
            Assert.Equal(_pendingOnly, friendships.Select(friendship => friendship.Status));
        }

        [Fact]
        public async Task Test_AcceptRequest_OfPendingRequest_ReturnsTrue()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Pending));

            bool wasAccepted = _friendshipRepository.AcceptRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            Assert.True(wasAccepted);
        }

        [Fact]
        public async Task Test_AcceptRequest_OfPendingRequest_MarksItAccepted()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Pending));

            _friendshipRepository.AcceptRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            List<Friendship> friendships = await _contextFactory.ListAsync<Friendship>();
            Assert.Equal(_acceptedOnly, friendships.Select(friendship => friendship.Status));
        }

        [Fact]
        public async Task Test_AcceptRequest_OfPendingRequest_StoresWhenItWasAnswered()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Pending));

            _friendshipRepository.AcceptRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            List<Friendship> friendships = await _contextFactory.ListAsync<Friendship>();
            Friendship answeredRequest = friendships.Single();
            Assert.NotNull(answeredRequest.RespondedAt);
        }

        [Fact]
        public async Task Test_AcceptRequest_InTheOtherDirection_ReturnsFalse()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Pending));

            bool wasAccepted = _friendshipRepository.AcceptRequest(SampleRecords.BetoId, SampleRecords.AnaId);

            Assert.False(wasAccepted);
        }

        [Fact]
        public async Task Test_AcceptRequest_OfAcceptedFriendship_ReturnsFalse()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Accepted));

            bool wasAccepted = _friendshipRepository.AcceptRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            Assert.False(wasAccepted);
        }

        [Fact]
        public void Test_AcceptRequest_WithoutRequest_ReturnsFalse()
        {
            bool wasAccepted = _friendshipRepository.AcceptRequest(SampleRecords.AnaId, SampleRecords.BetoId);

            Assert.False(wasAccepted);
        }

        [Fact]
        public async Task Test_ListByPlayer_WithSentAndReceived_ListsBoth()
        {
            await _contextFactory.AddAsync(
                CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Pending),
                CreateFriendship(SampleRecords.DaniId, SampleRecords.AnaId, FriendshipStatuses.Accepted));

            List<Friendship> friendships = _friendshipRepository.ListByPlayer(SampleRecords.AnaId);

            Assert.Equal(TwoFriendships, friendships.Count);
        }

        [Fact]
        public async Task Test_ListByPlayer_WithFriendshipOfOthers_LeavesItOut()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.BetoId, SampleRecords.DaniId, FriendshipStatuses.Accepted));

            List<Friendship> friendships = _friendshipRepository.ListByPlayer(SampleRecords.AnaId);

            Assert.Empty(friendships);
        }

        [Fact]
        public async Task Test_FindBetween_InTheOtherDirection_FindsTheRequester()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Pending));

            Friendship? friendship = _friendshipRepository.FindBetween(SampleRecords.BetoId, SampleRecords.AnaId);

            Assert.Equal(SampleRecords.AnaId, friendship?.RequesterId);
        }

        [Fact]
        public async Task Test_FindBetween_OfStrangers_ReturnsNull()
        {
            await _contextFactory.AddAsync(CreateFriendship(SampleRecords.AnaId, SampleRecords.BetoId, FriendshipStatuses.Accepted));

            Friendship? friendship = _friendshipRepository.FindBetween(SampleRecords.AnaId, SampleRecords.DaniId);

            Assert.Null(friendship);
        }

        private static Friendship CreateFriendship(int requesterId, int addresseeId, string status)
        {
            var friendship = new Friendship { RequesterId = requesterId, AddresseeId = addresseeId, Status = status, RequestedAt = SampleRecords.FirstMoment };

            return friendship;
        }
    }
}

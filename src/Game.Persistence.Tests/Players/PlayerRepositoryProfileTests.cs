using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class PlayerRepositoryProfileTests : IAsyncLifetime
    {
        private const string NewUsername = "ana_nueva";
        private const string AvatarReference = "avatar-ana.png";

        private readonly PlayerRepository _playerRepository = new PlayerRepository(SampleDatabase.ContextFactory);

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
        public async Task Test_FindAvatarReferenceAsync_WithoutAvatar_ReturnsNull()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            string? avatarReference = await _playerRepository.FindAvatarReferenceAsync(anaId);

            Assert.Null(avatarReference);
        }

        [Fact]
        public async Task Test_FindAvatarReferenceAsync_WithAvatar_ReturnsTheReference()
        {
            var ana = new Player { Username = SampleRecords.AnaUsername, Email = SampleRecords.AnaEmail, PasswordHash = SampleRecords.PasswordHash, AvatarReference = AvatarReference };
            await SampleRecords.AddAsync(ana);

            string? avatarReference = await _playerRepository.FindAvatarReferenceAsync(ana.PlayerId);

            Assert.Equal(AvatarReference, avatarReference);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithFreeUsername_ReturnsUpdated()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            ProfileUpdateOutcome updateOutcome = await _playerRepository.UpdateProfileAsync(anaId, NewUsername, null);

            Assert.Equal(ProfileUpdateOutcome.Updated, updateOutcome);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithFreeUsername_StoresTheNewUsername()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            await _playerRepository.UpdateProfileAsync(anaId, NewUsername, null);

            Player? storedPlayer = await SampleRecords.FindPlayerAsync(anaId);
            Assert.Equal(NewUsername, storedPlayer?.Username);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithAvatar_StoresTheReference()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            await _playerRepository.UpdateProfileAsync(anaId, SampleRecords.AnaUsername, AvatarReference);

            Player? storedPlayer = await SampleRecords.FindPlayerAsync(anaId);
            Assert.Equal(AvatarReference, storedPlayer?.AvatarReference);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithUsernameOfAnotherPlayer_ReturnsUsernameTaken()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            await SampleRecords.AddBetoAsync();

            ProfileUpdateOutcome updateOutcome = await _playerRepository.UpdateProfileAsync(anaId, SampleRecords.BetoUsername, null);

            Assert.Equal(ProfileUpdateOutcome.UsernameTaken, updateOutcome);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_OfUnknownPlayer_ReturnsPlayerNotFound()
        {
            ProfileUpdateOutcome updateOutcome = await _playerRepository.UpdateProfileAsync(SampleRecords.UnknownId, NewUsername, null);

            Assert.Equal(ProfileUpdateOutcome.PlayerNotFound, updateOutcome);
        }

        [Fact]
        public async Task Test_ListByIds_WithTwoIds_SortsByUsername()
        {
            int betoId = await SampleRecords.AddBetoAsync();
            int anaId = await SampleRecords.AddAnaAsync();

            List<Player> players = _playerRepository.ListByIds(new int[] { betoId, anaId });

            Assert.Equal(new string[] { SampleRecords.AnaUsername, SampleRecords.BetoUsername }, players.Select(player => player.Username));
        }

        [Fact]
        public async Task Test_ListByIdsAsync_WithUnknownId_LeavesItOut()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            List<Player> players = await _playerRepository.ListByIdsAsync(new int[] { anaId, SampleRecords.UnknownId });

            Assert.Single(players);
        }

        [Fact]
        public async Task Test_DeleteAsync_OfStoredPlayer_ReturnsTrue()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            bool wasDeleted = await _playerRepository.DeleteAsync(anaId);

            Assert.True(wasDeleted);
        }

        [Fact]
        public async Task Test_DeleteAsync_OfUnknownPlayer_ReturnsFalse()
        {
            bool wasDeleted = await _playerRepository.DeleteAsync(SampleRecords.UnknownId);

            Assert.False(wasDeleted);
        }

        [Fact]
        public async Task Test_DeleteAsync_OfPlayerWithAFriend_RemovesTheFriendship()
        {
            int anaId = await SampleRecords.AddAnaAsync();
            int betoId = await SampleRecords.AddBetoAsync();
            await SampleRecords.AddFriendshipAsync(anaId, betoId, FriendshipStatuses.Accepted);

            await _playerRepository.DeleteAsync(anaId);

            List<Friendship> friendships = await SampleRecords.ListFriendshipsAsync();
            Assert.Empty(friendships);
        }
    }
}

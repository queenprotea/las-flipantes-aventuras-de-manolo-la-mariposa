using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class PlayerRepositoryProfileTests
    {
        private const string NewUsername = "ana_nueva";
        private const string AvatarReference = "avatar-ana.png";
        private const string NewAvatarReference = "avatar-ana-2.png";
        private const int TwoPlayers = 2;

        private static readonly int[] _betoAndAnaIds = new int[] { SampleRecords.BetoId, SampleRecords.AnaId };
        private static readonly int[] _anaAndUnknownIds = new int[] { SampleRecords.AnaId, SampleRecords.UnknownId };
        private static readonly int[] _noIds = Array.Empty<int>();
        private static readonly string[] _anaThenBeto = new string[] { SampleRecords.AnaUsername, SampleRecords.BetoUsername };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly PlayerRepository _playerRepository;

        public PlayerRepositoryProfileTests()
        {
            _playerRepository = new PlayerRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_FindAvatarReferenceAsync_WithoutAvatar_ReturnsNull()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            string? avatarReference = await _playerRepository.FindAvatarReferenceAsync(SampleRecords.AnaId);

            Assert.Null(avatarReference);
        }

        [Fact]
        public async Task Test_FindAvatarReferenceAsync_WithAvatar_ReturnsTheReference()
        {
            await _contextFactory.AddAsync(CreateAnaWithAvatar());

            string? avatarReference = await _playerRepository.FindAvatarReferenceAsync(SampleRecords.AnaId);

            Assert.Equal(AvatarReference, avatarReference);
        }

        [Fact]
        public async Task Test_FindAvatarReferenceAsync_OfUnknownPlayer_ReturnsNull()
        {
            await _contextFactory.AddAsync(CreateAnaWithAvatar());

            string? avatarReference = await _playerRepository.FindAvatarReferenceAsync(SampleRecords.UnknownId);

            Assert.Null(avatarReference);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithFreeUsername_ReturnsUpdated()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            ProfileUpdateOutcome updateOutcome = await _playerRepository.UpdateProfileAsync(SampleRecords.AnaId, NewUsername, null);

            Assert.Equal(ProfileUpdateOutcome.Updated, updateOutcome);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithFreeUsername_StoresTheNewUsername()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            await _playerRepository.UpdateProfileAsync(SampleRecords.AnaId, NewUsername, null);

            List<Player> storedPlayers = await _contextFactory.ListAsync<Player>();
            Player storedAna = storedPlayers.Single();
            Assert.Equal(NewUsername, storedAna.Username);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithNewAvatar_StoresTheReference()
        {
            await _contextFactory.AddAsync(CreateAnaWithAvatar());

            await _playerRepository.UpdateProfileAsync(SampleRecords.AnaId, SampleRecords.AnaUsername, NewAvatarReference);

            List<Player> storedPlayers = await _contextFactory.ListAsync<Player>();
            Player storedAna = storedPlayers.Single();
            Assert.Equal(NewAvatarReference, storedAna.AvatarReference);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_WithoutAvatar_RemovesTheReference()
        {
            await _contextFactory.AddAsync(CreateAnaWithAvatar());

            await _playerRepository.UpdateProfileAsync(SampleRecords.AnaId, SampleRecords.AnaUsername, null);

            List<Player> storedPlayers = await _contextFactory.ListAsync<Player>();
            Player storedAna = storedPlayers.Single();
            Assert.Null(storedAna.AvatarReference);
        }

        [Fact]
        public async Task Test_UpdateProfileAsync_OfUnknownPlayer_ReturnsPlayerNotFound()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            ProfileUpdateOutcome updateOutcome = await _playerRepository.UpdateProfileAsync(SampleRecords.UnknownId, NewUsername, null);

            Assert.Equal(ProfileUpdateOutcome.PlayerNotFound, updateOutcome);
        }

        [Fact]
        public async Task Test_ListByIds_WithTwoIds_SortsByUsername()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateBeto(), SampleRecords.CreateAna(), SampleRecords.CreateDani());

            List<Player> players = _playerRepository.ListByIds(_betoAndAnaIds);

            Assert.Equal(_anaThenBeto, players.Select(player => player.Username));
        }

        [Fact]
        public async Task Test_ListByIds_WithUnknownId_LeavesItOut()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna(), SampleRecords.CreateBeto());

            List<Player> players = _playerRepository.ListByIds(_anaAndUnknownIds);

            Assert.Single(players);
        }

        [Fact]
        public async Task Test_ListByIdsAsync_WithTwoIds_ReturnsBoth()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateBeto(), SampleRecords.CreateAna(), SampleRecords.CreateDani());

            List<Player> players = await _playerRepository.ListByIdsAsync(_betoAndAnaIds);

            Assert.Equal(TwoPlayers, players.Count);
        }

        [Fact]
        public async Task Test_ListByIdsAsync_WithoutIds_ReturnsEmpty()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            List<Player> players = await _playerRepository.ListByIdsAsync(_noIds);

            Assert.Empty(players);
        }

        private static Player CreateAnaWithAvatar()
        {
            Player ana = SampleRecords.CreateAna();
            ana.AvatarReference = AvatarReference;

            return ana;
        }
    }
}

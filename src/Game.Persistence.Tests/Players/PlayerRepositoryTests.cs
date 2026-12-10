using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class PlayerRepositoryTests
    {
        private const string NewUsername = "lupe_flores";
        private const string NewEmail = "lupe@torres.mx";
        private const string AnaUsernameInCapitals = "ANA_GARCIA";
        private const string AnaEmailInCapitals = "ANA@TORRES.MX";
        private const string UnknownUsername = "nadie_aqui";
        private const string UnknownEmail = "nadie@torres.mx";
        private const string EmailIndex = "ux_player_email_lower";
        private const long ThreePlayers = 3;
        private const long NoPlayers = 0;

        private static readonly string[] _newUsernameOnly = new string[] { NewUsername };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly PlayerRepository _playerRepository;

        public PlayerRepositoryTests()
        {
            _playerRepository = new PlayerRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeUsernameAndEmail_ReturnsCreated()
        {
            PlayerCreation playerCreation = await _playerRepository.CreateAsync(NewUsername, NewEmail, SampleRecords.PasswordHash);

            Assert.Equal(PlayerCreationOutcome.Created, playerCreation.Outcome);
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeUsernameAndEmail_ReturnsTheNewPlayerId()
        {
            PlayerCreation playerCreation = await _playerRepository.CreateAsync(NewUsername, NewEmail, SampleRecords.PasswordHash);

            Assert.NotNull(playerCreation.PlayerId);
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeUsernameAndEmail_StoresTheUsername()
        {
            await _playerRepository.CreateAsync(NewUsername, NewEmail, SampleRecords.PasswordHash);

            List<Player> storedPlayers = await _contextFactory.ListAsync<Player>();
            Assert.Equal(_newUsernameOnly, storedPlayers.Select(storedPlayer => storedPlayer.Username));
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeUsernameAndEmail_StoresThePasswordHash()
        {
            await _playerRepository.CreateAsync(NewUsername, NewEmail, SampleRecords.PasswordHash);

            List<Player> storedPlayers = await _contextFactory.ListAsync<Player>();
            Player storedPlayer = storedPlayers.Single();
            Assert.Equal(SampleRecords.PasswordHash, storedPlayer.PasswordHash);
        }

        [Fact]
        public void Test_DetermineTakenOutcome_OfTheUsernameIndex_ReturnsUsernameTaken()
        {
            PlayerCreationOutcome takenOutcome = PlayerRepository.DetermineTakenOutcome(PlayerRepository.UsernameIndex);

            Assert.Equal(PlayerCreationOutcome.UsernameTaken, takenOutcome);
        }

        [Fact]
        public void Test_DetermineTakenOutcome_OfTheEmailIndex_ReturnsEmailTaken()
        {
            PlayerCreationOutcome takenOutcome = PlayerRepository.DetermineTakenOutcome(EmailIndex);

            Assert.Equal(PlayerCreationOutcome.EmailTaken, takenOutcome);
        }

        [Fact]
        public async Task Test_FindByUsernameAsync_WithStoredUsername_ReturnsThePlayer()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna(), SampleRecords.CreateBeto());

            Player? foundPlayer = await _playerRepository.FindByUsernameAsync(SampleRecords.AnaUsername);

            Assert.Equal(SampleRecords.AnaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByUsernameAsync_WithUsernameInCapitals_ReturnsThePlayer()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            Player? foundPlayer = await _playerRepository.FindByUsernameAsync(AnaUsernameInCapitals);

            Assert.Equal(SampleRecords.AnaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByUsernameAsync_WithUnknownUsername_ReturnsNull()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            Player? foundPlayer = await _playerRepository.FindByUsernameAsync(UnknownUsername);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_FindByUsername_WithUsernameInCapitals_ReturnsThePlayer()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            Player? foundPlayer = _playerRepository.FindByUsername(AnaUsernameInCapitals);

            Assert.Equal(SampleRecords.AnaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByUsername_WithUnknownUsername_ReturnsNull()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            Player? foundPlayer = _playerRepository.FindByUsername(UnknownUsername);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_FindByEmailAsync_WithEmailInCapitals_ReturnsThePlayer()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna(), SampleRecords.CreateBeto());

            Player? foundPlayer = await _playerRepository.FindByEmailAsync(AnaEmailInCapitals);

            Assert.Equal(SampleRecords.AnaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByEmailAsync_WithUnknownEmail_ReturnsNull()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            Player? foundPlayer = await _playerRepository.FindByEmailAsync(UnknownEmail);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_FindByIdAsync_WithStoredId_ReturnsItsUsername()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna(), SampleRecords.CreateBeto());

            Player? foundPlayer = await _playerRepository.FindByIdAsync(SampleRecords.BetoId);

            Assert.Equal(SampleRecords.BetoUsername, foundPlayer?.Username);
        }

        [Fact]
        public async Task Test_FindByIdAsync_WithUnknownId_ReturnsNull()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            Player? foundPlayer = await _playerRepository.FindByIdAsync(SampleRecords.UnknownId);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_CountAsync_WithThreePlayers_ReturnsThree()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna(), SampleRecords.CreateBeto(), SampleRecords.CreateDani());

            long playerCount = await _playerRepository.CountAsync();

            Assert.Equal(ThreePlayers, playerCount);
        }

        [Fact]
        public async Task Test_CountAsync_WithoutPlayers_ReturnsZero()
        {
            long playerCount = await _playerRepository.CountAsync();

            Assert.Equal(NoPlayers, playerCount);
        }
    }
}

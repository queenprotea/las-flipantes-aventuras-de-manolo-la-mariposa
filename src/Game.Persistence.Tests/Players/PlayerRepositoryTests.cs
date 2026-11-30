using System.Collections.Generic;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class PlayerRepositoryTests : IAsyncLifetime
    {
        private const string NewUsername = "lupe_flores";
        private const string NewEmail = "lupe@torres.mx";
        private const string AnaUsernameInCapitals = "ANA_GARCIA";
        private const string AnaEmailInCapitals = "ANA@TORRES.MX";
        private const string UnknownUsername = "nadie_aqui";
        private const string UnknownEmail = "nadie@torres.mx";
        private const long ThreePlayers = 3;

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
        public async Task Test_CreateAsync_WithFreeUsernameAndEmail_ReturnsCreated()
        {
            PlayerCreationOutcome creationOutcome = await _playerRepository.CreateAsync(NewUsername, NewEmail, SampleRecords.PasswordHash);

            Assert.Equal(PlayerCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_WithFreeUsernameAndEmail_StoresThePlayer()
        {
            await _playerRepository.CreateAsync(NewUsername, NewEmail, SampleRecords.PasswordHash);

            List<string> storedUsernames = await SampleRecords.ListUsernamesAsync();
            Assert.Contains(NewUsername, storedUsernames);
        }

        [Fact]
        public async Task Test_CreateAsync_WithTakenUsername_ReturnsUsernameTaken()
        {
            await SampleRecords.AddAnaAsync();

            PlayerCreationOutcome creationOutcome = await _playerRepository.CreateAsync(SampleRecords.AnaUsername, NewEmail, SampleRecords.PasswordHash);

            Assert.Equal(PlayerCreationOutcome.UsernameTaken, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_WithTakenUsernameInOtherCase_ReturnsUsernameTaken()
        {
            await SampleRecords.AddAnaAsync();

            PlayerCreationOutcome creationOutcome = await _playerRepository.CreateAsync(AnaUsernameInCapitals, NewEmail, SampleRecords.PasswordHash);

            Assert.Equal(PlayerCreationOutcome.UsernameTaken, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_WithTakenEmail_ReturnsEmailTaken()
        {
            await SampleRecords.AddAnaAsync();

            PlayerCreationOutcome creationOutcome = await _playerRepository.CreateAsync(NewUsername, SampleRecords.AnaEmail, SampleRecords.PasswordHash);

            Assert.Equal(PlayerCreationOutcome.EmailTaken, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_WithTakenEmailInOtherCase_ReturnsEmailTaken()
        {
            await SampleRecords.AddAnaAsync();

            PlayerCreationOutcome creationOutcome = await _playerRepository.CreateAsync(NewUsername, AnaEmailInCapitals, SampleRecords.PasswordHash);

            Assert.Equal(PlayerCreationOutcome.EmailTaken, creationOutcome);
        }

        [Fact]
        public async Task Test_FindByUsernameAsync_WithStoredUsername_ReturnsThePlayer()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            Player? foundPlayer = await _playerRepository.FindByUsernameAsync(SampleRecords.AnaUsername);

            Assert.Equal(anaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByUsernameAsync_InOtherCase_ReturnsThePlayer()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            Player? foundPlayer = await _playerRepository.FindByUsernameAsync(AnaUsernameInCapitals);

            Assert.Equal(anaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByUsernameAsync_WithUnknownUsername_ReturnsNull()
        {
            await SampleRecords.AddAnaAsync();

            Player? foundPlayer = await _playerRepository.FindByUsernameAsync(UnknownUsername);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_FindByUsername_WithStoredUsername_ReturnsThePlayer()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            Player? foundPlayer = _playerRepository.FindByUsername(SampleRecords.AnaUsername);

            Assert.Equal(anaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByUsername_WithUnknownUsername_ReturnsNull()
        {
            await SampleRecords.AddAnaAsync();

            Player? foundPlayer = _playerRepository.FindByUsername(UnknownUsername);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_FindByEmailAsync_InOtherCase_ReturnsThePlayer()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            Player? foundPlayer = await _playerRepository.FindByEmailAsync(AnaEmailInCapitals);

            Assert.Equal(anaId, foundPlayer?.PlayerId);
        }

        [Fact]
        public async Task Test_FindByEmailAsync_WithUnknownEmail_ReturnsNull()
        {
            await SampleRecords.AddAnaAsync();

            Player? foundPlayer = await _playerRepository.FindByEmailAsync(UnknownEmail);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_FindByIdAsync_WithStoredId_ReturnsItsUsername()
        {
            int anaId = await SampleRecords.AddAnaAsync();

            Player? foundPlayer = await _playerRepository.FindByIdAsync(anaId);

            Assert.Equal(SampleRecords.AnaUsername, foundPlayer?.Username);
        }

        [Fact]
        public async Task Test_FindByIdAsync_WithUnknownId_ReturnsNull()
        {
            Player? foundPlayer = await _playerRepository.FindByIdAsync(SampleRecords.UnknownId);

            Assert.Null(foundPlayer);
        }

        [Fact]
        public async Task Test_CountAsync_WithThreePlayers_ReturnsThree()
        {
            await SampleRecords.AddAnaAsync();
            await SampleRecords.AddBetoAsync();
            await SampleRecords.AddDaniAsync();

            long playerCount = await _playerRepository.CountAsync();

            Assert.Equal(ThreePlayers, playerCount);
        }
    }
}

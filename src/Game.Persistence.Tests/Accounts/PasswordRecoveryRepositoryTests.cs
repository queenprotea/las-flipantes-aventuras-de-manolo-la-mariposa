using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class PasswordRecoveryRepositoryTests : IAsyncLifetime
    {
        private const string FirstCode = "482915";
        private const string SecondCode = "731046";
        private const string NewPasswordHash = "$2a$11$hash.nuevo.de.prueba.que.no.se.revisa.aqui";

        private readonly PasswordRecoveryRepository _recoveryRepository = new PasswordRecoveryRepository(SampleDatabase.ContextFactory);

        private int _anaId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _anaId = await SampleRecords.AddAnaAsync();
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_ReplaceAsync_WithoutPreviousCode_StoresTheCode()
        {
            PasswordRecovery newRecovery = CreateRecovery(SecondCode);

            await _recoveryRepository.ReplaceAsync(newRecovery);

            PasswordRecovery? storedRecovery = await SampleRecords.FindRecoveryAsync(_anaId);
            Assert.Equal(SecondCode, storedRecovery?.Code);
        }

        [Fact]
        public async Task Test_ReplaceAsync_WithPreviousCode_ReplacesTheCode()
        {
            await SampleRecords.AddAsync(CreateRecovery(FirstCode));
            PasswordRecovery newRecovery = CreateRecovery(SecondCode);

            await _recoveryRepository.ReplaceAsync(newRecovery);

            PasswordRecovery? storedRecovery = await SampleRecords.FindRecoveryAsync(_anaId);
            Assert.Equal(SecondCode, storedRecovery?.Code);
        }

        [Fact]
        public async Task Test_FindAsync_OfStoredRecovery_ReturnsTheCode()
        {
            await SampleRecords.AddAsync(CreateRecovery(FirstCode));

            PasswordRecovery? foundRecovery = await _recoveryRepository.FindAsync(_anaId);

            Assert.Equal(FirstCode, foundRecovery?.Code);
        }

        [Fact]
        public async Task Test_FindAsync_WithoutRecovery_ReturnsNull()
        {
            PasswordRecovery? foundRecovery = await _recoveryRepository.FindAsync(_anaId);

            Assert.Null(foundRecovery);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithPendingRecovery_ReturnsTrue()
        {
            await SampleRecords.AddAsync(CreateRecovery(FirstCode));

            bool wasCompleted = await _recoveryRepository.CompleteAsync(_anaId, NewPasswordHash);

            Assert.True(wasCompleted);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithPendingRecovery_StoresTheNewHash()
        {
            await SampleRecords.AddAsync(CreateRecovery(FirstCode));

            await _recoveryRepository.CompleteAsync(_anaId, NewPasswordHash);

            Player? storedPlayer = await SampleRecords.FindPlayerAsync(_anaId);
            Assert.Equal(NewPasswordHash, storedPlayer?.PasswordHash);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithPendingRecovery_RemovesTheRecovery()
        {
            await SampleRecords.AddAsync(CreateRecovery(FirstCode));

            await _recoveryRepository.CompleteAsync(_anaId, NewPasswordHash);

            PasswordRecovery? storedRecovery = await SampleRecords.FindRecoveryAsync(_anaId);
            Assert.Null(storedRecovery);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithoutRecovery_ReturnsFalse()
        {
            bool wasCompleted = await _recoveryRepository.CompleteAsync(_anaId, NewPasswordHash);

            Assert.False(wasCompleted);
        }

        private PasswordRecovery CreateRecovery(string code)
        {
            var recovery = new PasswordRecovery { PlayerId = _anaId, Code = code, CreatedAt = SampleRecords.FarAhead };

            return recovery;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class PasswordRecoveryRepositoryTests
    {
        private const string FirstCode = "482915";
        private const string SecondCode = "731046";
        private const string NewPasswordHash = "$2a$11$hash.nuevo.de.prueba";

        private static readonly string[] _secondCodeOnly = new string[] { SecondCode };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly PasswordRecoveryRepository _recoveryRepository;

        public PasswordRecoveryRepositoryTests()
        {
            _recoveryRepository = new PasswordRecoveryRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_ReplaceAsync_WithoutPreviousCode_StoresTheCode()
        {
            PasswordRecovery newRecovery = CreateRecoveryOfAna(SecondCode);

            await _recoveryRepository.ReplaceAsync(newRecovery);

            List<PasswordRecovery> storedRecoveries = await _contextFactory.ListAsync<PasswordRecovery>();
            Assert.Equal(_secondCodeOnly, storedRecoveries.Select(storedRecovery => storedRecovery.Code));
        }

        [Fact]
        public async Task Test_ReplaceAsync_WithPreviousCode_KeepsOnlyTheNewCode()
        {
            await _contextFactory.AddAsync(CreateRecoveryOfAna(FirstCode));
            PasswordRecovery newRecovery = CreateRecoveryOfAna(SecondCode);

            await _recoveryRepository.ReplaceAsync(newRecovery);

            List<PasswordRecovery> storedRecoveries = await _contextFactory.ListAsync<PasswordRecovery>();
            Assert.Equal(_secondCodeOnly, storedRecoveries.Select(storedRecovery => storedRecovery.Code));
        }

        [Fact]
        public async Task Test_FindAsync_OfStoredRecovery_ReturnsTheCode()
        {
            await _contextFactory.AddAsync(CreateRecoveryOfAna(FirstCode));

            PasswordRecovery? foundRecovery = await _recoveryRepository.FindAsync(SampleRecords.AnaId);

            Assert.Equal(FirstCode, foundRecovery?.Code);
        }

        [Fact]
        public async Task Test_FindAsync_WithoutRecovery_ReturnsNull()
        {
            PasswordRecovery? foundRecovery = await _recoveryRepository.FindAsync(SampleRecords.AnaId);

            Assert.Null(foundRecovery);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithPendingRecovery_ReturnsTrue()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());
            await _contextFactory.AddAsync(CreateRecoveryOfAna(FirstCode));

            bool wasCompleted = await _recoveryRepository.CompleteAsync(SampleRecords.AnaId, NewPasswordHash);

            Assert.True(wasCompleted);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithPendingRecovery_StoresTheNewHash()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());
            await _contextFactory.AddAsync(CreateRecoveryOfAna(FirstCode));

            await _recoveryRepository.CompleteAsync(SampleRecords.AnaId, NewPasswordHash);

            List<Player> storedPlayers = await _contextFactory.ListAsync<Player>();
            Player storedAna = storedPlayers.Single();
            Assert.Equal(NewPasswordHash, storedAna.PasswordHash);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithPendingRecovery_RemovesTheCode()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());
            await _contextFactory.AddAsync(CreateRecoveryOfAna(FirstCode));

            await _recoveryRepository.CompleteAsync(SampleRecords.AnaId, NewPasswordHash);

            List<PasswordRecovery> storedRecoveries = await _contextFactory.ListAsync<PasswordRecovery>();
            Assert.Empty(storedRecoveries);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithoutRecovery_ReturnsFalse()
        {
            await _contextFactory.AddAsync(SampleRecords.CreateAna());

            bool wasCompleted = await _recoveryRepository.CompleteAsync(SampleRecords.AnaId, NewPasswordHash);

            Assert.False(wasCompleted);
        }

        [Fact]
        public async Task Test_CompleteAsync_WithoutPlayer_KeepsTheCode()
        {
            await _contextFactory.AddAsync(CreateRecoveryOfAna(FirstCode));

            await _recoveryRepository.CompleteAsync(SampleRecords.AnaId, NewPasswordHash);

            List<PasswordRecovery> storedRecoveries = await _contextFactory.ListAsync<PasswordRecovery>();
            Assert.Single(storedRecoveries);
        }

        private static PasswordRecovery CreateRecoveryOfAna(string code)
        {
            var recovery = new PasswordRecovery { PlayerId = SampleRecords.AnaId, Code = code, CreatedAt = SampleRecords.FirstMoment };

            return recovery;
        }
    }
}

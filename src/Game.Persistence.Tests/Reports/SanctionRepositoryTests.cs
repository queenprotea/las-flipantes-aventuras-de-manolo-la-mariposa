using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class SanctionRepositoryTests : IAsyncLifetime
    {
        private const short FirstLevel = 1;
        private const short SecondLevel = 2;
        private const int TwoSanctions = 2;

        private static readonly DateTime _firstThreshold = new DateTime(2030, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _firstBanEnd = new DateTime(2030, 1, 16, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _beforeTheBan = new DateTime(2030, 1, 15, 9, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _duringTheBan = new DateTime(2030, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _afterTheBan = new DateTime(2030, 1, 17, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _secondThreshold = new DateTime(2030, 1, 20, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _secondBanEnd = new DateTime(2030, 1, 21, 10, 0, 0, DateTimeKind.Utc);

        private readonly SanctionRepository _sanctionRepository = new SanctionRepository(SampleDatabase.ContextFactory);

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
        public async Task Test_FindInForceAsync_DuringTemporaryBan_ReturnsIt()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(_anaId, _duringTheBan);

            Assert.Equal(FirstLevel, sanctionInForce?.Level);
        }

        [Fact]
        public async Task Test_FindInForceAsync_AfterTemporaryBan_ReturnsNull()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(_anaId, _afterTheBan);

            Assert.Null(sanctionInForce);
        }

        [Fact]
        public async Task Test_FindInForceAsync_BeforeItStarts_ReturnsNull()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(_anaId, _beforeTheBan);

            Assert.Null(sanctionInForce);
        }

        [Fact]
        public async Task Test_FindInForceAsync_WithPermanentAndTemporary_ReturnsThePermanent()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));
            await SampleRecords.AddAsync(CreatePermanentBan(_firstThreshold));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(_anaId, _duringTheBan);

            Assert.True(sanctionInForce?.IsPermanent);
        }

        [Fact]
        public async Task Test_HasPermanentAsync_WithPermanentBan_ReturnsTrue()
        {
            await SampleRecords.AddAsync(CreatePermanentBan(_firstThreshold));

            bool hasPermanentBan = await _sanctionRepository.HasPermanentAsync(_anaId);

            Assert.True(hasPermanentBan);
        }

        [Fact]
        public async Task Test_HasPermanentAsync_WithOnlyTemporaryBan_ReturnsFalse()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));

            bool hasPermanentBan = await _sanctionRepository.HasPermanentAsync(_anaId);

            Assert.False(hasPermanentBan);
        }

        [Fact]
        public async Task Test_FindLatestThresholdAsync_WithTwoSanctions_ReturnsTheLatest()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));
            await SampleRecords.AddAsync(CreateTemporaryBan(SecondLevel, _secondThreshold, _secondBanEnd));

            DateTime? latestThreshold = await _sanctionRepository.FindLatestThresholdAsync(_anaId);

            Assert.Equal(_secondThreshold, latestThreshold);
        }

        [Fact]
        public async Task Test_FindLatestThresholdAsync_WithoutSanctions_ReturnsNull()
        {
            DateTime? latestThreshold = await _sanctionRepository.FindLatestThresholdAsync(_anaId);

            Assert.Null(latestThreshold);
        }

        [Fact]
        public async Task Test_CountAsync_WithTwoSanctions_ReturnsTwo()
        {
            await SampleRecords.AddAsync(CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd));
            await SampleRecords.AddAsync(CreateTemporaryBan(SecondLevel, _secondThreshold, _secondBanEnd));

            int sanctionCount = await _sanctionRepository.CountAsync(_anaId);

            Assert.Equal(TwoSanctions, sanctionCount);
        }

        [Fact]
        public async Task Test_CreateAsync_OfTemporaryBan_StoresIt()
        {
            Sanction newSanction = CreateTemporaryBan(FirstLevel, _firstThreshold, _firstBanEnd);

            await _sanctionRepository.CreateAsync(newSanction);

            List<Sanction> storedSanctions = await SampleRecords.ListAsync<Sanction>();
            Assert.Single(storedSanctions);
        }

        [Fact]
        public async Task Test_CreateAsync_WithEndBeforeStart_ThrowsDbUpdateException()
        {
            Sanction newSanction = CreateTemporaryBan(FirstLevel, _firstBanEnd, _firstThreshold);

            await Assert.ThrowsAsync<DbUpdateException>(() => _sanctionRepository.CreateAsync(newSanction));
        }

        private Sanction CreateTemporaryBan(short level, DateTime thresholdAt, DateTime endsAt)
        {
            var temporaryBan = new Sanction
            {
                PlayerId = _anaId,
                Level = level,
                IsPermanent = false,
                ThresholdAt = thresholdAt,
                StartsAt = thresholdAt,
                EndsAt = endsAt,
            };

            return temporaryBan;
        }

        private Sanction CreatePermanentBan(DateTime thresholdAt)
        {
            var permanentBan = new Sanction
            {
                PlayerId = _anaId,
                IsPermanent = true,
                ThresholdAt = thresholdAt,
                StartsAt = thresholdAt,
            };

            return permanentBan;
        }
    }
}

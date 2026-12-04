using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class SanctionRepositoryTests
    {
        private const int FirstSanctionId = 1;
        private const int SecondSanctionId = 2;
        private const short FirstLevel = 1;
        private const short SecondLevel = 2;
        private const int TwoSanctions = 2;

        private static readonly DateTime _firstThreshold = new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _firstBanEnd = new DateTime(2026, 11, 21, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _beforeTheBan = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _duringTheBan = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _afterTheBan = new DateTime(2026, 11, 22, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _secondThreshold = new DateTime(2026, 11, 25, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _secondBanEnd = new DateTime(2026, 11, 26, 10, 0, 0, DateTimeKind.Utc);

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly SanctionRepository _sanctionRepository;

        public SanctionRepositoryTests()
        {
            _sanctionRepository = new SanctionRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_FindInForceAsync_DuringATemporaryBan_ReturnsItsLevel()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(SampleRecords.AnaId, _duringTheBan);

            Assert.Equal(FirstLevel, sanctionInForce?.Level);
        }

        [Fact]
        public async Task Test_FindInForceAsync_AfterATemporaryBan_ReturnsNull()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(SampleRecords.AnaId, _afterTheBan);

            Assert.Null(sanctionInForce);
        }

        [Fact]
        public async Task Test_FindInForceAsync_BeforeTheBanStarts_ReturnsNull()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(SampleRecords.AnaId, _beforeTheBan);

            Assert.Null(sanctionInForce);
        }

        [Fact]
        public async Task Test_FindInForceAsync_WithPermanentAndTemporaryBans_ReturnsThePermanent()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel), CreatePermanentBan(SecondSanctionId));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(SampleRecords.AnaId, _duringTheBan);

            Assert.Equal(SecondSanctionId, sanctionInForce?.SanctionId);
        }

        [Fact]
        public async Task Test_FindInForceAsync_WithBanOfAnotherPlayer_ReturnsNull()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.BetoId, FirstLevel));

            Sanction? sanctionInForce = await _sanctionRepository.FindInForceAsync(SampleRecords.AnaId, _duringTheBan);

            Assert.Null(sanctionInForce);
        }

        [Fact]
        public async Task Test_HasPermanentAsync_WithPermanentBan_ReturnsTrue()
        {
            await _contextFactory.AddAsync(CreatePermanentBan(FirstSanctionId));

            bool hasPermanentBan = await _sanctionRepository.HasPermanentAsync(SampleRecords.AnaId);

            Assert.True(hasPermanentBan);
        }

        [Fact]
        public async Task Test_HasPermanentAsync_WithOnlyTemporaryBan_ReturnsFalse()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel));

            bool hasPermanentBan = await _sanctionRepository.HasPermanentAsync(SampleRecords.AnaId);

            Assert.False(hasPermanentBan);
        }

        [Fact]
        public async Task Test_FindLatestThresholdAsync_WithTwoSanctions_ReturnsTheLatest()
        {
            Sanction secondBan = CreateTemporaryBan(SecondSanctionId, SampleRecords.AnaId, SecondLevel);
            secondBan.ThresholdAt = _secondThreshold;
            secondBan.StartsAt = _secondThreshold;
            secondBan.EndsAt = _secondBanEnd;
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel), secondBan);

            DateTime? latestThreshold = await _sanctionRepository.FindLatestThresholdAsync(SampleRecords.AnaId);

            Assert.Equal(_secondThreshold, latestThreshold);
        }

        [Fact]
        public async Task Test_FindLatestThresholdAsync_WithoutSanctions_ReturnsNull()
        {
            DateTime? latestThreshold = await _sanctionRepository.FindLatestThresholdAsync(SampleRecords.AnaId);

            Assert.Null(latestThreshold);
        }

        [Fact]
        public async Task Test_CountAsync_WithTwoSanctions_ReturnsTwo()
        {
            await _contextFactory.AddAsync(CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel), CreatePermanentBan(SecondSanctionId));

            int sanctionCount = await _sanctionRepository.CountAsync(SampleRecords.AnaId);

            Assert.Equal(TwoSanctions, sanctionCount);
        }

        [Fact]
        public async Task Test_CreateAsync_OfTemporaryBan_StoresIt()
        {
            Sanction newSanction = CreateTemporaryBan(FirstSanctionId, SampleRecords.AnaId, FirstLevel);

            await _sanctionRepository.CreateAsync(newSanction);

            List<Sanction> storedSanctions = await _contextFactory.ListAsync<Sanction>();
            Assert.Single(storedSanctions);
        }

        private static Sanction CreateTemporaryBan(int sanctionId, int playerId, short level)
        {
            var temporaryBan = new Sanction
            {
                SanctionId = sanctionId,
                PlayerId = playerId,
                Level = level,
                IsPermanent = false,
                ThresholdAt = _firstThreshold,
                StartsAt = _firstThreshold,
                EndsAt = _firstBanEnd,
            };

            return temporaryBan;
        }

        private static Sanction CreatePermanentBan(int sanctionId)
        {
            var permanentBan = new Sanction
            {
                SanctionId = sanctionId,
                PlayerId = SampleRecords.AnaId,
                IsPermanent = true,
                ThresholdAt = _firstThreshold,
                StartsAt = _firstThreshold,
            };

            return permanentBan;
        }
    }
}

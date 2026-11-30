using System;
using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class ReportRepositoryTests : IAsyncLifetime
    {
        private const string ReportedText = "mensaje ofensivo";
        private const int NoOccasions = 0;
        private const int OneOccasion = 1;
        private const int TwoOccasions = 2;

        private readonly ReportRepository _reportRepository = new ReportRepository(SampleDatabase.ContextFactory);

        private int _anaId;
        private int _betoId;
        private int _daniId;
        private int _roomId;

        public async Task InitializeAsync()
        {
            await SampleDatabase.ResetAsync();
            _anaId = await SampleRecords.AddAnaAsync();
            _betoId = await SampleRecords.AddBetoAsync();
            _daniId = await SampleRecords.AddDaniAsync();
            _roomId = await SampleRecords.AddRoomAsync(SampleRecords.FirstRoomCode);
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_CreateAsync_OfMessage_ReturnsCreated()
        {
            Report newReport = CreateReport(_roomId, _betoId, SampleRecords.FarAhead);

            ReportCreationOutcome creationOutcome = await _reportRepository.CreateAsync(newReport);

            Assert.Equal(ReportCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_FromUnknownPlayer_ReturnsPlayerMissing()
        {
            Report newReport = CreateReport(_roomId, SampleRecords.UnknownId, SampleRecords.FarAhead);

            ReportCreationOutcome creationOutcome = await _reportRepository.CreateAsync(newReport);

            Assert.Equal(ReportCreationOutcome.PlayerMissing, creationOutcome);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithTwoReportsOfTheSameRoom_CountsOne()
        {
            await SampleRecords.AddAsync(CreateReport(_roomId, _betoId, SampleRecords.FarAhead));
            await SampleRecords.AddAsync(CreateReport(_roomId, _daniId, SampleRecords.FarAhead));

            int occasionCount = await _reportRepository.CountOccasionsAsync(_anaId, null);

            Assert.Equal(OneOccasion, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithReportsInTwoRooms_CountsTwo()
        {
            int secondRoomId = await SampleRecords.AddRoomAsync(SampleRecords.SecondRoomCode);
            await SampleRecords.AddAsync(CreateReport(_roomId, _betoId, SampleRecords.FarAhead));
            await SampleRecords.AddAsync(CreateReport(secondRoomId, _betoId, SampleRecords.FarAhead));

            int occasionCount = await _reportRepository.CountOccasionsAsync(_anaId, null);

            Assert.Equal(TwoOccasions, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithThreshold_CountsOnlyLaterReports()
        {
            int secondRoomId = await SampleRecords.AddRoomAsync(SampleRecords.SecondRoomCode);
            await SampleRecords.AddAsync(CreateReport(_roomId, _betoId, SampleRecords.FarAhead));
            await SampleRecords.AddAsync(CreateReport(secondRoomId, _betoId, SampleRecords.LaterFarAhead));

            int occasionCount = await _reportRepository.CountOccasionsAsync(_anaId, SampleRecords.FarAhead);

            Assert.Equal(OneOccasion, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithoutReports_ReturnsZero()
        {
            int occasionCount = await _reportRepository.CountOccasionsAsync(_anaId, null);

            Assert.Equal(NoOccasions, occasionCount);
        }

        private Report CreateReport(int roomId, int reporterId, DateTime createdAt)
        {
            var report = new Report
            {
                ReporterPlayerId = reporterId,
                ReportedPlayerId = _anaId,
                RoomId = roomId,
                ReportedText = ReportedText,
                CreatedAt = createdAt,
            };

            return report;
        }
    }
}

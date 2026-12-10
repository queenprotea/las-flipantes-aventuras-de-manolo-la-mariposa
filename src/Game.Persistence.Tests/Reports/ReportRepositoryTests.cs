using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class ReportRepositoryTests
    {
        private const string ReportedForeignKey = "fk_report_reported";
        private const string ReportedText = "mensaje ofensivo";
        private const int FirstMatchId = 1;
        private const int SecondMatchId = 2;
        private const int FirstReportId = 1;
        private const int SecondReportId = 2;
        private const int NoOccasions = 0;
        private const int OneOccasion = 1;
        private const int TwoOccasions = 2;

        private static readonly string[] _reportedTextOnly = new string[] { ReportedText };

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly ReportRepository _reportRepository;

        public ReportRepositoryTests()
        {
            _reportRepository = new ReportRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_CreateAsync_OfAMessage_ReturnsCreated()
        {
            Report newReport = CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment);

            ReportCreationOutcome creationOutcome = await _reportRepository.CreateAsync(newReport);

            Assert.Equal(ReportCreationOutcome.Created, creationOutcome);
        }

        [Fact]
        public async Task Test_CreateAsync_OfAMessage_StoresTheReportedText()
        {
            Report newReport = CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment);

            await _reportRepository.CreateAsync(newReport);

            List<Report> storedReports = await _contextFactory.ListAsync<Report>();
            Assert.Equal(_reportedTextOnly, storedReports.Select(storedReport => storedReport.ReportedText));
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithTwoReportsInTheSameRoom_CountsOne()
        {
            await _contextFactory.AddAsync(
                CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment),
                CreateReportAgainstAna(SecondReportId, SampleRecords.FirstRoomId, SampleRecords.SecondMoment));

            int occasionCount = await _reportRepository.CountOccasionsAsync(SampleRecords.AnaId, null);

            Assert.Equal(OneOccasion, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithReportsInTwoRooms_CountsTwo()
        {
            await _contextFactory.AddAsync(
                CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment),
                CreateReportAgainstAna(SecondReportId, SampleRecords.SecondRoomId, SampleRecords.FirstMoment));

            int occasionCount = await _reportRepository.CountOccasionsAsync(SampleRecords.AnaId, null);

            Assert.Equal(TwoOccasions, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_WithReportsInTwoMatchesOfTheSameRoom_CountsTwo()
        {
            Report firstReport = CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment);
            firstReport.MatchId = FirstMatchId;
            Report secondReport = CreateReportAgainstAna(SecondReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment);
            secondReport.MatchId = SecondMatchId;
            await _contextFactory.AddAsync(firstReport, secondReport);

            int occasionCount = await _reportRepository.CountOccasionsAsync(SampleRecords.AnaId, null);

            Assert.Equal(TwoOccasions, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_AfterAThreshold_CountsOnlyLaterReports()
        {
            await _contextFactory.AddAsync(
                CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment),
                CreateReportAgainstAna(SecondReportId, SampleRecords.SecondRoomId, SampleRecords.SecondMoment));

            int occasionCount = await _reportRepository.CountOccasionsAsync(SampleRecords.AnaId, SampleRecords.FirstMoment);

            Assert.Equal(OneOccasion, occasionCount);
        }

        [Fact]
        public async Task Test_CountOccasionsAsync_OfPlayerWithoutReports_ReturnsZero()
        {
            await _contextFactory.AddAsync(CreateReportAgainstAna(FirstReportId, SampleRecords.FirstRoomId, SampleRecords.FirstMoment));

            int occasionCount = await _reportRepository.CountOccasionsAsync(SampleRecords.BetoId, null);

            Assert.Equal(NoOccasions, occasionCount);
        }

        [Fact]
        public void Test_IsMissingPlaceViolation_OfTheRoomForeignKey_ReturnsTrue()
        {
            DbUpdateException violation = SampleViolations.CreateForeignKeyViolationOf(ReportRepository.RoomForeignKey);

            bool isMissingPlaceViolation = ReportRepository.IsMissingPlaceViolation(violation);

            Assert.True(isMissingPlaceViolation);
        }

        [Fact]
        public void Test_IsMissingPlaceViolation_OfTheMatchForeignKey_ReturnsTrue()
        {
            DbUpdateException violation = SampleViolations.CreateForeignKeyViolationOf(ReportRepository.MatchForeignKey);

            bool isMissingPlaceViolation = ReportRepository.IsMissingPlaceViolation(violation);

            Assert.True(isMissingPlaceViolation);
        }

        [Fact]
        public void Test_IsMissingPlaceViolation_OfTheReportedForeignKey_ReturnsFalse()
        {
            DbUpdateException violation = SampleViolations.CreateForeignKeyViolationOf(ReportedForeignKey);

            bool isMissingPlaceViolation = ReportRepository.IsMissingPlaceViolation(violation);

            Assert.False(isMissingPlaceViolation);
        }

        private static Report CreateReportAgainstAna(int reportId, int roomId, DateTime createdAt)
        {
            var report = new Report
            {
                ReportId = reportId,
                ReporterPlayerId = SampleRecords.BetoId,
                ReportedPlayerId = SampleRecords.AnaId,
                RoomId = roomId,
                ReportedText = ReportedText,
                CreatedAt = createdAt,
            };

            return report;
        }
    }
}

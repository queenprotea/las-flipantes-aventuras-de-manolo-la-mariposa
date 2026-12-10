using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Game.Persistence;

namespace Game.Services.Tests
{
    internal sealed class RecordingReportRepository : IReportRepository
    {
        internal List<Report> Reports { get; } = new List<Report>();

        internal bool IsRoomMissing { get; set; }

        public Task<ReportCreationOutcome> CreateAsync(Report newReport)
        {
            ReportCreationOutcome creationOutcome = ReportCreationOutcome.RoomMissing;
            if (!IsRoomMissing)
            {
                Reports.Add(newReport);
                creationOutcome = ReportCreationOutcome.Created;
            }

            Task<ReportCreationOutcome> creation = Task.FromResult(creationOutcome);

            return creation;
        }

        public Task<int> CountOccasionsAsync(int reportedPlayerId, DateTime? thresholdAt)
        {
            int occasionCount = Reports.Count(report => (report.ReportedPlayerId == reportedPlayerId) && ((thresholdAt is null) || (report.CreatedAt > thresholdAt)));
            Task<int> counting = Task.FromResult(occasionCount);

            return counting;
        }
    }
}

using System;
using System.Globalization;
using System.Threading.Tasks;

using Game.Persistence;

using log4net;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Game.Services
{
    public sealed class ReportRecorder
    {
        private const string NotStartedMessage = "The sanction policy was not set; Start must run before reports are recorded.";
        private const string ReportRecordedMessage = "Player {0} reported a message of player {1} in room {2}.";
        private const string TemporaryBanAppliedMessage = "Player {0} received a ban of level {1} until {2:O}.";
        private const string PermanentBanAppliedMessage = "Player {0} received a permanent ban.";
        private const string ReportPlaceMissingMessage = "The report of player {0} about a message in room {1} was not recorded because the room or its match is not in the database.";
        private const string SanctionFailedMessage = "The database could not be used while judging the sanction of player {0}; the next report judges it again.";

        private static readonly ILog _log = LogManager.GetLogger(typeof(ReportRecorder));

        private readonly IReportRepository _reportRepository;
        private readonly ISanctionRepository _sanctionRepository;
        private readonly TimeProvider _timeProvider;

        private SanctionPolicy? _sanctionPolicy;

        public ReportRecorder(IReportRepository reportRepository, ISanctionRepository sanctionRepository, TimeProvider timeProvider)
        {
            _reportRepository = reportRepository;
            _sanctionRepository = sanctionRepository;
            _timeProvider = timeProvider;
        }

        public void Start(SanctionPolicy sanctionPolicy)
        {
            _sanctionPolicy = sanctionPolicy;
        }

        internal async Task<ReportCreationOutcome> RecordReportAsync(int reporterOwnerId, ReportTarget reportTarget)
        {
            SanctionPolicy sanctionPolicy = RequirePolicy();
            var newReport = new Report
            {
                ReporterPlayerId = reporterOwnerId,
                ReportedPlayerId = reportTarget.AuthorOwnerId,
                RoomId = reportTarget.RoomId,
                ReportedText = reportTarget.MessageText,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime,
            };
            ReportCreationOutcome creationOutcome = await _reportRepository.CreateAsync(newReport);
            if (creationOutcome == ReportCreationOutcome.Created)
            {
                _log.InfoFormat(CultureInfo.InvariantCulture, ReportRecordedMessage, reporterOwnerId, reportTarget.AuthorOwnerId, reportTarget.RoomId);
                await JudgeSanctionAfterReportAsync(newReport, sanctionPolicy);
            }
            else if (creationOutcome == ReportCreationOutcome.RoomMissing)
            {
                _log.WarnFormat(CultureInfo.InvariantCulture, ReportPlaceMissingMessage, reporterOwnerId, reportTarget.RoomId);
            }

            return creationOutcome;
        }

        private async Task JudgeSanctionAfterReportAsync(Report recordedReport, SanctionPolicy sanctionPolicy)
        {
            try
            {
                await ApplySanctionIfThresholdReachedAsync(recordedReport, sanctionPolicy);
            }
            catch (NpgsqlException exception)
            {
                LogSanctionFailure(recordedReport, exception);
            }
            catch (DbUpdateException exception)
            {
                LogSanctionFailure(recordedReport, exception);
            }
        }

        private static void LogSanctionFailure(Report recordedReport, Exception exception)
        {
            _log.Error(string.Format(CultureInfo.InvariantCulture, SanctionFailedMessage, recordedReport.ReportedPlayerId), exception);
        }

        private async Task ApplySanctionIfThresholdReachedAsync(Report recordedReport, SanctionPolicy sanctionPolicy)
        {
            int reportedPlayerId = recordedReport.ReportedPlayerId;
            DateTime? latestThresholdAt = await _sanctionRepository.FindLatestThresholdAsync(reportedPlayerId);
            int occasionCount = await _reportRepository.CountOccasionsAsync(reportedPlayerId, latestThresholdAt);
            if (occasionCount < sanctionPolicy.ThresholdOccasions)
            {
                return;
            }

            int previousSanctionCount = await _sanctionRepository.CountAsync(reportedPlayerId);
            Sanction newSanction = sanctionPolicy.BuildSanction(reportedPlayerId, previousSanctionCount, recordedReport.CreatedAt);
            await _sanctionRepository.CreateAsync(newSanction);
            LogAppliedSanction(newSanction);
        }

        private static void LogAppliedSanction(Sanction appliedSanction)
        {
            if (appliedSanction.IsPermanent)
            {
                _log.InfoFormat(CultureInfo.InvariantCulture, PermanentBanAppliedMessage, appliedSanction.PlayerId);
            }
            else
            {
                _log.InfoFormat(CultureInfo.InvariantCulture, TemporaryBanAppliedMessage, appliedSanction.PlayerId, appliedSanction.Level, appliedSanction.EndsAt);
            }
        }

        private SanctionPolicy RequirePolicy()
        {
            SanctionPolicy sanctionPolicy = _sanctionPolicy ?? throw new InvalidOperationException(NotStartedMessage);

            return sanctionPolicy;
        }
    }
}

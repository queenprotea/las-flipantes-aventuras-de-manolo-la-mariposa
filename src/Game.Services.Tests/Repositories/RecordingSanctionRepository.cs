using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Game.Persistence;

namespace Game.Services.Tests
{
    internal sealed class RecordingSanctionRepository : ISanctionRepository
    {
        internal List<Sanction> Sanctions { get; } = new List<Sanction>();

        public Task<Sanction?> FindInForceAsync(int playerId, DateTime checkedAt)
        {
            Sanction? sanctionInForce = Sanctions.Find(sanction => IsInForce(sanction, playerId, checkedAt));
            Task<Sanction?> finding = Task.FromResult(sanctionInForce);

            return finding;
        }

        public Task<bool> HasPermanentAsync(int playerId)
        {
            Task<bool> checking = Task.FromResult(Sanctions.Exists(sanction => (sanction.PlayerId == playerId) && sanction.IsPermanent));

            return checking;
        }

        public Task<DateTime?> FindLatestThresholdAsync(int playerId)
        {
            DateTime? latestThresholdAt = Sanctions.Where(sanction => sanction.PlayerId == playerId).Max(sanction => (DateTime?)sanction.ThresholdAt);
            Task<DateTime?> finding = Task.FromResult(latestThresholdAt);

            return finding;
        }

        public Task<int> CountAsync(int playerId)
        {
            Task<int> counting = Task.FromResult(Sanctions.Count(sanction => sanction.PlayerId == playerId));

            return counting;
        }

        public Task CreateAsync(Sanction newSanction)
        {
            Sanctions.Add(newSanction);
            Task creation = Task.CompletedTask;

            return creation;
        }

        private static bool IsInForce(Sanction sanction, int playerId, DateTime checkedAt)
        {
            bool hasStarted = (sanction.PlayerId == playerId) && (sanction.StartsAt <= checkedAt);
            bool isOngoing = (sanction.EndsAt is null) || (sanction.EndsAt > checkedAt);
            bool isInForce = hasStarted && isOngoing;

            return isInForce;
        }
    }
}

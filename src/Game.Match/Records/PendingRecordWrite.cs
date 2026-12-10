using Game.Persistence;

namespace Game.Match
{
    internal sealed record PendingRecordWrite(MatchFinish? MatchFinish, int? CheckpointMatchId, int AttemptNumber);
}

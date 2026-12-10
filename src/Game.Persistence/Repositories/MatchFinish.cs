using System;
using System.Collections.Generic;

namespace Game.Persistence
{
    public sealed record MatchFinish(int MatchId, string EndReason, DateTime FinishedAt, IReadOnlyList<MatchParticipant> PlayerResults);
}

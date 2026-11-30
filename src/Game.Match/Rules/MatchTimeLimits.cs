using System;

namespace Game.Match
{
    public readonly record struct MatchTimeLimits(TimeSpan StepTime, TimeSpan ReconnectionTime, int AbsentAfterExpiredSteps = 0);
}

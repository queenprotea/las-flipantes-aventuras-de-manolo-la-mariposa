using System;
using System.Collections.Generic;

namespace Game.Match
{
    public sealed record MatchResumption(MatchTimeLimits TimeLimits, IReadOnlyDictionary<int, MatchRuleSet> RuleSetsBySeatCount, TimeSpan ResumeTime);
}

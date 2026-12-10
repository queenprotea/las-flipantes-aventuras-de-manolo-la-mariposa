using Game.Contracts;

namespace Torres.Client.Flows
{
    internal sealed record MatchDetailOutcome(MatchDetailResponse? Detail, bool HasServerAnswered);
}

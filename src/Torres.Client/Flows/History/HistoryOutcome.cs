using Game.Contracts;

namespace Torres.Client.Flows
{
    internal sealed record HistoryOutcome(MatchHistoryResponse? Page, bool HasServerAnswered);
}

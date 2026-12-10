namespace Torres.Client.Flows
{
    internal sealed record FriendsOutcome(bool NeedsRender, string? FailureKey, bool ShowsSentRequests);
}

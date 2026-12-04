namespace Torres.Client.Flows
{
    internal enum ServerCheckState
    {
        Checking,
        Ready,
        Unreachable,
        UntrustedServer,
    }
}

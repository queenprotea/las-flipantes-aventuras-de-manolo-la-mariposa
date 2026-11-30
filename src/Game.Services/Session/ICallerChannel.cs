using Game.Contracts;

namespace Game.Services
{
    public interface ICallerChannel
    {
        string? FindCallerSessionId();

        IGameSessionNoticeReceiver GetNoticeReceiver();
    }
}

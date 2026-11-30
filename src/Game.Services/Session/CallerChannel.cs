using CoreWCF;

using Game.Contracts;

namespace Game.Services
{
    public sealed class CallerChannel : ICallerChannel
    {
        public string? FindCallerSessionId()
        {
            string? callerSessionId = OperationContext.Current?.SessionId;

            return callerSessionId;
        }

        public IGameSessionNoticeReceiver GetNoticeReceiver()
        {
            IGameSessionNoticeReceiver noticeReceiver = OperationContext.Current.GetCallbackChannel<IGameSessionNoticeReceiver>();

            return noticeReceiver;
        }
    }
}

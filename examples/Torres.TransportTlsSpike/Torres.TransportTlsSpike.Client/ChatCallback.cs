using System;
using System.ServiceModel;
using System.Threading.Tasks;

using Torres.TransportTlsSpike.Contracts;

namespace Torres.TransportTlsSpike.Client
{
    [CallbackBehavior(UseSynchronizationContext = false)]
    internal sealed class ChatCallback : IChatCallback
    {
        private readonly string _ownName;
        private readonly TaskCompletionSource<string> _firstChat = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<string> _firstPeerChat = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        internal ChatCallback(string ownName)
        {
            _ownName = ownName;
        }

        internal Task<string> FirstChat => _firstChat.Task;

        internal Task<string> FirstPeerChat => _firstPeerChat.Task;

        public void ChatReceived(string text)
        {
            _firstChat.TrySetResult(text);
            bool comesFromPeer = !text.StartsWith(_ownName + SpikeConstants.ChatAuthorSeparator, StringComparison.Ordinal);
            if (comesFromPeer)
            {
                _firstPeerChat.TrySetResult(text);
            }
        }
    }
}

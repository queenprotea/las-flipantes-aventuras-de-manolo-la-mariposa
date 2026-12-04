using System;
using System.Collections.Concurrent;

using CoreWCF;

using Torres.TransportTlsSpike.Contracts;

namespace Torres.TransportTlsSpike.Server
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerSession)]
    public sealed class ChatService : IChatSession
    {
        private static readonly ConcurrentDictionary<string, IChatCallback> ConnectedPlayers = new ConcurrentDictionary<string, IChatCallback>();

        private string _userName = string.Empty;

        public string SignIn(string userName, string password)
        {
            _userName = userName;
            IChatCallback callback = OperationContext.Current.GetCallbackChannel<IChatCallback>();
            ConnectedPlayers[userName] = callback;
            if (callback is ICommunicationObject watchedChannel)
            {
                watchedChannel.Closed += (sender, eventArgs) => Leave(userName, callback);
                watchedChannel.Faulted += (sender, eventArgs) => Leave(userName, callback);
            }
            Console.WriteLine($"SignIn recibido: usuario={userName}, contraseña de {password.Length} caracteres; conectados: {ConnectedPlayers.Count}");
            string greeting = $"hola {userName}";

            return greeting;
        }

        public void SendChat(string text)
        {
            Console.WriteLine($"Chat recibido de {_userName}: {text}");
            string line = $"{_userName}{SpikeConstants.ChatAuthorSeparator}{text}";
            foreach (var player in ConnectedPlayers)
            {
                try
                {
                    player.Value.ChatReceived(line);
                }
                catch (Exception failure) when (failure is CommunicationException || failure is TimeoutException || failure is ObjectDisposedException)
                {
                    Console.WriteLine($"No se pudo avisar a {player.Key}: {failure.GetType().Name}");
                    Leave(player.Key, player.Value);
                }
            }
        }

        private static void Leave(string userName, IChatCallback callback)
        {
            if (ConnectedPlayers.TryRemove(new System.Collections.Generic.KeyValuePair<string, IChatCallback>(userName, callback)))
            {
                Console.WriteLine($"Salió {userName}; conectados: {ConnectedPlayers.Count}");
            }
        }
    }
}

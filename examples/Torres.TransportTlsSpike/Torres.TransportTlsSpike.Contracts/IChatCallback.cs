using System.ServiceModel;

namespace Torres.TransportTlsSpike.Contracts
{
    public interface IChatCallback
    {
        [OperationContract(IsOneWay = true)]
        void ChatReceived(string text);
    }
}

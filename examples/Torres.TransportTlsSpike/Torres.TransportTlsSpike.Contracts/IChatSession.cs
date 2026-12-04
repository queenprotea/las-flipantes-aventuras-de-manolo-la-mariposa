using System.ServiceModel;

namespace Torres.TransportTlsSpike.Contracts
{
    [ServiceContract(SessionMode = SessionMode.Required, CallbackContract = typeof(IChatCallback))]
    public interface IChatSession
    {
        [OperationContract(IsInitiating = true)]
        string SignIn(string userName, string password);

        [OperationContract(IsOneWay = true, IsInitiating = false)]
        void SendChat(string text);
    }
}

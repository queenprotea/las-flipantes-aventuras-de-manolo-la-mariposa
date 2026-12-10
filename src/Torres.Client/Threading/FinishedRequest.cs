using System;
using System.ServiceModel;

namespace Torres.Client.Threading
{
    internal sealed record FinishedRequest<TReply>(bool IsSuccessful, TReply? Reply, Exception? Failure)
    {
        internal bool HasServerAnswered => Failure is FaultException;
    }
}

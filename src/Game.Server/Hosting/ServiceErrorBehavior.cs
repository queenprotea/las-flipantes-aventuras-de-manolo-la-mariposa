using System.Collections.ObjectModel;

using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.Dispatcher;

using Game.Services;

namespace Game.Server
{
    internal sealed class ServiceErrorBehavior : IEndpointBehavior
    {
        private readonly ServiceErrorLogger _errorLogger;

        internal ServiceErrorBehavior(ServiceErrorLogger errorLogger)
        {
            _errorLogger = errorLogger;
        }

        public void AddBindingParameters(ServiceEndpoint endpoint, BindingParameterCollection bindingParameters)
        {
        }

        public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime clientRuntime)
        {
        }

        public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher endpointDispatcher)
        {
            Collection<IErrorHandler> errorHandlers = endpointDispatcher.ChannelDispatcher.ErrorHandlers;
            if (!errorHandlers.Contains(_errorLogger))
            {
                errorHandlers.Add(_errorLogger);
            }
        }

        public void Validate(ServiceEndpoint endpoint)
        {
        }
    }
}

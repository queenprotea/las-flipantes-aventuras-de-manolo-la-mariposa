using System;
using System.Globalization;

using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Dispatcher;

using log4net;

namespace Game.Services
{
    public sealed class ServiceErrorLogger : IErrorHandler
    {
        private const string UnexpectedFailureReason = "The server could not complete the request.";
        private const string PlayerFailureMessage = "The operation {0} failed unexpectedly for player {1}; the caller received a generic fault.";
        private const string GuestFailureMessage = "The operation {0} failed unexpectedly for guest {1}; the caller received a generic fault.";
        private const string AnonymousFailureMessage = "The operation {0} failed unexpectedly for a caller without a game session; the caller received a generic fault.";
        private const string UnknownOperation = "unknown";

        private static readonly ILog _log = LogManager.GetLogger(typeof(ServiceErrorLogger));

        private readonly SessionRegistry _sessionRegistry;

        public ServiceErrorLogger(SessionRegistry sessionRegistry)
        {
            ArgumentNullException.ThrowIfNull(sessionRegistry);

            _sessionRegistry = sessionRegistry;
        }

        public bool HandleError(Exception error)
        {
            ArgumentNullException.ThrowIfNull(error);
            bool keepsSession = true;

            return keepsSession;
        }

        public void ProvideFault(Exception error, MessageVersion version, ref Message fault)
        {
            ArgumentNullException.ThrowIfNull(error);
            ArgumentNullException.ThrowIfNull(version);

            if (error is FaultException)
            {
                return;
            }

            LogUnexpectedFailure(error);
            var genericFault = new FaultException(UnexpectedFailureReason);
            fault = Message.CreateMessage(version, genericFault.CreateMessageFault(), genericFault.Action);
        }

        private void LogUnexpectedFailure(Exception error)
        {
            string operationName = OperationContext.Current?.IncomingMessageHeaders?.Action ?? UnknownOperation;
            SessionOwner? callerOwner = _sessionRegistry.FindCaller()?.Owner;
            string failureMessage;
            if (callerOwner is null)
            {
                failureMessage = string.Format(CultureInfo.InvariantCulture, AnonymousFailureMessage, operationName);
            }
            else if (callerOwner.IsGuest)
            {
                failureMessage = string.Format(CultureInfo.InvariantCulture, GuestFailureMessage, operationName, callerOwner.OwnerId);
            }
            else
            {
                failureMessage = string.Format(CultureInfo.InvariantCulture, PlayerFailureMessage, operationName, callerOwner.OwnerId);
            }

            _log.Error(failureMessage, error);
        }
    }
}

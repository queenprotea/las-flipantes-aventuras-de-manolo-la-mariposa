using System.Globalization;

using CoreWCF;

using log4net;

namespace Game.Services
{
    internal static class AccountOwnerGuard
    {
        private const string SessionNotOpenMessage = "The session has not been opened with a valid session token.";
        private const string GuestNotAllowedMessage = "Guests cannot use {0}.";
        private const string GuestRejectedMessage = "Guest {0} tried to use {1} and was rejected.";

        private static readonly ILog _log = LogManager.GetLogger(typeof(AccountOwnerGuard));

        internal static SessionOwner RequireAccountOwner(SessionRegistry sessionRegistry, string featureName)
        {
            SessionOwner accountOwner = RequireAccountSession(sessionRegistry, featureName).Owner;

            return accountOwner;
        }

        internal static PlayerSession RequireSession(SessionRegistry sessionRegistry)
        {
            PlayerSession? caller = sessionRegistry.FindCaller();
            if (caller is null)
            {
                throw new FaultException(SessionNotOpenMessage);
            }

            return caller;
        }

        internal static PlayerSession RequireAccountSession(SessionRegistry sessionRegistry, string featureName)
        {
            PlayerSession caller = RequireSession(sessionRegistry);
            if (caller.Owner.IsGuest)
            {
                _log.WarnFormat(CultureInfo.InvariantCulture, GuestRejectedMessage, caller.Owner.OwnerId, featureName);
                string rejectionReason = string.Format(CultureInfo.InvariantCulture, GuestNotAllowedMessage, featureName);
                throw new FaultException(rejectionReason);
            }

            return caller;
        }
    }
}

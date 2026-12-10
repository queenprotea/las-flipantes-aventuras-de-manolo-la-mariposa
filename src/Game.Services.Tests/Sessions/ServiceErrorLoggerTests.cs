using System;

using CoreWCF;
using CoreWCF.Channels;

using Xunit;

namespace Game.Services.Tests
{
    public sealed class ServiceErrorLoggerTests
    {
        private const string InternalDetail = "relation \"torres.player\" does not exist";
        private const string BusinessReason = "The friends of the player are not available right now.";
        private const int LargestFaultBytes = 65536;

        private static readonly MessageVersion _messageVersion = MessageVersion.Soap12WSAddressing10;

        private readonly CallerSessions _callerSessions = new CallerSessions();
        private readonly ServiceErrorLogger _errorLogger;

        public ServiceErrorLoggerTests()
        {
            _errorLogger = new ServiceErrorLogger(_callerSessions.Registry);
        }

        [Fact]
        public void Test_HandleError_OfAnUnexpectedFailure_KeepsTheSession()
        {
            bool keepsSession = _errorLogger.HandleError(new InvalidOperationException(InternalDetail));

            Assert.True(keepsSession);
        }

        [Fact]
        public void Test_ProvideFault_OfAnUnexpectedFailure_ProvidesAFault()
        {
            Message? fault = null;

            _errorLogger.ProvideFault(new InvalidOperationException(InternalDetail), _messageVersion, ref fault);

            Assert.NotNull(fault);
        }

        [Fact]
        public void Test_ProvideFault_OfAnUnexpectedFailure_HidesTheFailureText()
        {
            Message? fault = null;

            _errorLogger.ProvideFault(new InvalidOperationException(InternalDetail), _messageVersion, ref fault);

            string faultReason = ReadReason(fault);
            Assert.DoesNotContain(InternalDetail, faultReason, StringComparison.Ordinal);
        }

        [Fact]
        public void Test_ProvideFault_OfAPlayerFailure_ProvidesAFault()
        {
            _callerSessions.Open(SamplePlayers.Ana);
            Message? fault = null;

            _errorLogger.ProvideFault(new InvalidOperationException(InternalDetail), _messageVersion, ref fault);

            Assert.NotNull(fault);
        }

        [Fact]
        public void Test_ProvideFault_OfAGuestFailure_ProvidesAFault()
        {
            _callerSessions.Open(SamplePlayers.CaroGuest);
            Message? fault = null;

            _errorLogger.ProvideFault(new InvalidOperationException(InternalDetail), _messageVersion, ref fault);

            Assert.NotNull(fault);
        }

        [Fact]
        public void Test_ProvideFault_OfAFaultException_LeavesTheFaultUnchanged()
        {
            Message? fault = null;

            _errorLogger.ProvideFault(new FaultException(BusinessReason), _messageVersion, ref fault);

            Assert.Null(fault);
        }

        private static string ReadReason(Message? fault)
        {
            Message providedFault = fault ?? throw new InvalidOperationException(InternalDetail);
            string faultReason = MessageFault.CreateFault(providedFault, LargestFaultBytes).Reason.GetMatchingTranslation().Text;

            return faultReason;
        }
    }
}

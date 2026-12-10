using System.Threading.Tasks;

using Game.Contracts;

using Torres.Client.Flows;
using Torres.Client.Localization;

using Xunit;

namespace Torres.Client.Tests
{
    public sealed class DisconnectionFlowTests
    {
        private readonly RecordingGameSessionConnection _gameSessionConnection = new RecordingGameSessionConnection();
        private readonly DisconnectionFlow _disconnectionFlow;

        public DisconnectionFlowTests()
        {
            _disconnectionFlow = new DisconnectionFlow(_gameSessionConnection, SampleClients.CreateSessionOfAna());
        }

        [Fact]
        public void Test_TakeOutcome_WhenReconnectingFails_ShowsTheServerError()
        {
            _gameSessionConnection.ReopenReply = SampleClients.CreateFailedCallAsync<OpenSessionResult>();
            _disconnectionFlow.Retry();

            DisconnectionOutcome? outcome = _disconnectionFlow.TakeOutcome();

            Notice serverError = Notice.CreateServerError();
            Assert.Equal(serverError, outcome?.Notice);
        }

        [Fact]
        public void Test_TakeOutcome_WhenTheAccountIsGone_RefusesWithTheAccountGoneNotice()
        {
            _gameSessionConnection.ReopenReply = Task.FromResult(new OpenSessionResult { Status = OpenSessionStatus.AccountNotFound });
            _disconnectionFlow.Retry();

            _disconnectionFlow.TakeOutcome();

            Assert.Equal(TextKeys.Login.AccountGone, _disconnectionFlow.RefusalNoticeKey);
        }

        [Fact]
        public void Test_TakeOutcome_WhenTheTokenIsRejected_RefusesWithTheServerError()
        {
            _gameSessionConnection.ReopenReply = Task.FromResult(new OpenSessionResult { Status = OpenSessionStatus.InvalidSessionToken });
            _disconnectionFlow.Retry();

            _disconnectionFlow.TakeOutcome();

            Assert.Equal(TextKeys.Common.ServerErrorTitle, _disconnectionFlow.RefusalNoticeKey);
        }
    }
}

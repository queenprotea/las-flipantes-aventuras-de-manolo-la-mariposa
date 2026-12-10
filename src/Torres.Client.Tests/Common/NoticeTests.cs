using Torres.Client.Flows;
using Torres.Client.Localization;

using Xunit;

namespace Torres.Client.Tests
{
    public sealed class NoticeTests
    {
        [Fact]
        public void Test_CreateRequestFailure_WhenTheServerAnswered_ReturnsTheServiceUnavailableNotice()
        {
            Notice failureNotice = Notice.CreateRequestFailure(true);

            Assert.Equal(Notice.CreateServiceUnavailable(), failureNotice);
        }

        [Fact]
        public void Test_CreateRequestFailure_WhenTheServerDidNotAnswer_ReturnsTheServerError()
        {
            Notice failureNotice = Notice.CreateRequestFailure(false);

            Assert.Equal(Notice.CreateServerError(), failureNotice);
        }

        [Fact]
        public void Test_ChooseFailureKey_WhenTheServerAnswered_ReturnsTheServiceUnavailableTitle()
        {
            string failureKey = Notice.ChooseFailureKey(true);

            Assert.Equal(TextKeys.Common.ServiceUnavailableTitle, failureKey);
        }

        [Fact]
        public void Test_ChooseFailureKey_WhenTheServerDidNotAnswer_ReturnsTheServerErrorTitle()
        {
            string failureKey = Notice.ChooseFailureKey(false);

            Assert.Equal(TextKeys.Common.ServerErrorTitle, failureKey);
        }
    }
}

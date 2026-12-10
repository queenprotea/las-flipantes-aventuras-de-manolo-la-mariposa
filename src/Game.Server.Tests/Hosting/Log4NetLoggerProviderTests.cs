using Microsoft.Extensions.Logging;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class Log4NetLoggerProviderTests
    {
        private const string CategoryName = "Game.Server.Tests";

        [Fact]
        public void Test_CreateLogger_ForACategory_CreatesALog4NetLogger()
        {
            using var provider = new Log4NetLoggerProvider();

            ILogger logger = provider.CreateLogger(CategoryName);

            Assert.IsType<Log4NetLogger>(logger);
        }
    }
}

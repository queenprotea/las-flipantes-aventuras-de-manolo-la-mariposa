using System;

using log4net;

using Microsoft.Extensions.Logging;

namespace Game.Server
{
    internal sealed class Log4NetLoggerProvider : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName)
        {
            ArgumentNullException.ThrowIfNull(categoryName);

            var categoryLogger = new Log4NetLogger(LogManager.GetLogger(typeof(Log4NetLoggerProvider).Assembly, categoryName));

            return categoryLogger;
        }

        public void Dispose()
        {
        }
    }
}

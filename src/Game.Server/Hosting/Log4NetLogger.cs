using System;

using log4net;

using Microsoft.Extensions.Logging;

namespace Game.Server
{
    internal sealed class Log4NetLogger : ILogger
    {
        private readonly ILog _categoryLog;

        internal Log4NetLogger(ILog categoryLog)
        {
            _categoryLog = categoryLog;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            ArgumentNullException.ThrowIfNull(state);
            IDisposable? noScope = null;

            return noScope;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            bool isEnabled = logLevel switch
            {
                LogLevel.Trace or LogLevel.Debug => _categoryLog.IsDebugEnabled,
                LogLevel.Information => _categoryLog.IsInfoEnabled,
                LogLevel.Warning => _categoryLog.IsWarnEnabled,
                LogLevel.Error => _categoryLog.IsErrorEnabled,
                LogLevel.Critical => _categoryLog.IsFatalEnabled,
                LogLevel.None => false,
                _ => throw new ArgumentOutOfRangeException(nameof(logLevel)),
            };

            return isEnabled;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(formatter);

            if (!IsEnabled(logLevel))
            {
                return;
            }

            string logMessage = formatter(state, exception);
            switch (logLevel)
            {
                case LogLevel.Trace:
                    _categoryLog.Debug(logMessage);
                    break;

                case LogLevel.Debug:
                    _categoryLog.Debug(logMessage);
                    break;

                case LogLevel.Information:
                    _categoryLog.Info(logMessage);
                    break;

                case LogLevel.Warning:
                    _categoryLog.Warn(logMessage, exception);
                    break;

                case LogLevel.Error:
                    _categoryLog.Error(logMessage, exception);
                    break;

                case LogLevel.Critical:
                    _categoryLog.Fatal(logMessage, exception);
                    break;

                default:
                    break;
            }
        }
    }
}

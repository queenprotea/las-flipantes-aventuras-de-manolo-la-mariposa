using System;

using log4net;
using log4net.Appender;
using log4net.Config;
using log4net.Core;
using log4net.Repository.Hierarchy;

using Microsoft.Extensions.Logging;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class Log4NetLoggerTests
    {
        private const string CategoryName = "Game.Server.Tests";
        private const string LogMessage = "The match result could not be saved.";
        private const string FailureText = "The database is not answering.";
        private const string DebugLevelName = "DEBUG";
        private const string InfoLevelName = "INFO";
        private const string WarnLevelName = "WARN";
        private const string ErrorLevelName = "ERROR";
        private const string FatalLevelName = "FATAL";
        private const int EventNumber = 1;
        private const LogLevel UnknownLevel = (LogLevel)7;

        private static readonly EventId _eventId = new EventId(EventNumber);

        private readonly InvalidOperationException _failure = new InvalidOperationException(FailureText);
        private readonly MemoryAppender _memoryAppender = new MemoryAppender();
        private readonly Hierarchy _repository;
        private readonly Log4NetLogger _logger;

        public Log4NetLoggerTests()
        {
            _repository = (Hierarchy)LogManager.CreateRepository(Guid.NewGuid().ToString());
            BasicConfigurator.Configure(_repository, _memoryAppender);
            _repository.Root.Level = Level.All;
            _logger = new Log4NetLogger(LogManager.GetLogger(_repository.Name, CategoryName));
        }

        [Theory]
        [InlineData(LogLevel.Trace)]
        [InlineData(LogLevel.Debug)]
        [InlineData(LogLevel.Information)]
        [InlineData(LogLevel.Warning)]
        [InlineData(LogLevel.Error)]
        [InlineData(LogLevel.Critical)]
        public void Test_IsEnabled_WithEveryLevelOn_ReturnsTrue(LogLevel logLevel)
        {
            bool isEnabled = _logger.IsEnabled(logLevel);

            Assert.True(isEnabled);
        }

        [Theory]
        [InlineData(LogLevel.Trace)]
        [InlineData(LogLevel.Debug)]
        [InlineData(LogLevel.Information)]
        public void Test_IsEnabled_BelowTheConfiguredLevel_ReturnsFalse(LogLevel logLevel)
        {
            _repository.Root.Level = Level.Warn;

            bool isEnabled = _logger.IsEnabled(logLevel);

            Assert.False(isEnabled);
        }

        [Fact]
        public void Test_IsEnabled_ForNone_ReturnsFalse()
        {
            bool isEnabled = _logger.IsEnabled(LogLevel.None);

            Assert.False(isEnabled);
        }

        [Fact]
        public void Test_IsEnabled_WithAnUnknownLevel_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _logger.IsEnabled(UnknownLevel));
        }

        [Theory]
        [InlineData(LogLevel.Trace, DebugLevelName)]
        [InlineData(LogLevel.Debug, DebugLevelName)]
        [InlineData(LogLevel.Information, InfoLevelName)]
        [InlineData(LogLevel.Warning, WarnLevelName)]
        [InlineData(LogLevel.Error, ErrorLevelName)]
        [InlineData(LogLevel.Critical, FatalLevelName)]
        public void Test_Log_WithEveryLevelOn_WritesTheMatchingLevel(LogLevel logLevel, string expectedLevelName)
        {
            _logger.Log(logLevel, _eventId, LogMessage, _failure, FormatState);

            LoggingEvent writtenEvent = _memoryAppender.GetEvents()[0];
            Assert.Equal(expectedLevelName, writtenEvent.Level?.Name);
        }

        [Fact]
        public void Test_Log_BelowTheConfiguredLevel_WritesNothing()
        {
            _repository.Root.Level = Level.Warn;

            _logger.Log(LogLevel.Information, _eventId, LogMessage, _failure, FormatState);

            Assert.Empty(_memoryAppender.GetEvents());
        }

        [Fact]
        public void Test_Log_WithAMessage_WritesTheFormattedMessage()
        {
            _logger.Log(LogLevel.Information, _eventId, LogMessage, _failure, FormatState);

            LoggingEvent writtenEvent = _memoryAppender.GetEvents()[0];
            Assert.Equal(LogMessage, writtenEvent.RenderedMessage);
        }

        [Theory]
        [InlineData(LogLevel.Warning)]
        [InlineData(LogLevel.Error)]
        [InlineData(LogLevel.Critical)]
        public void Test_Log_WithAFailure_KeepsTheFailure(LogLevel logLevel)
        {
            _logger.Log(logLevel, _eventId, LogMessage, _failure, FormatState);

            LoggingEvent writtenEvent = _memoryAppender.GetEvents()[0];
            Assert.Same(_failure, writtenEvent.ExceptionObject);
        }

        [Fact]
        public void Test_BeginScope_WithAnyState_ReturnsNoScope()
        {
            IDisposable? scope = _logger.BeginScope(LogMessage);

            Assert.Null(scope);
        }

        private static string FormatState(string state, Exception? failure)
        {
            return state;
        }
    }
}

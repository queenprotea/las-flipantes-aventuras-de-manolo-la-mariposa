using System;
using System.Linq;
using System.Threading;

using log4net;
using log4net.Appender;
using log4net.Config;
using log4net.Core;

namespace Game.Match.Tests
{
    internal static class SampleLogs
    {
        private static readonly Lock _setupLock = new Lock();

        private static MemoryAppender? _memoryAppender;

        internal static int CountEvents(Level level, string messageText)
        {
            LoggingEvent[] loggedEvents = ReadAppender().GetEvents();
            int eventCount = loggedEvents.Count(loggedEvent => (loggedEvent.Level == level) && (loggedEvent.RenderedMessage ?? string.Empty).Contains(messageText, StringComparison.Ordinal));

            return eventCount;
        }

        internal static void StartRecording()
        {
            ReadAppender();
        }

        private static MemoryAppender ReadAppender()
        {
            MemoryAppender memoryAppender;
            lock (_setupLock)
            {
                if (_memoryAppender is null)
                {
                    _memoryAppender = new MemoryAppender();
                    BasicConfigurator.Configure(LogManager.GetRepository(typeof(SampleLogs).Assembly), _memoryAppender);
                }

                memoryAppender = _memoryAppender;
            }

            return memoryAppender;
        }
    }
}

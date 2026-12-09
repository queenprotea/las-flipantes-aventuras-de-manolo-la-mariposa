using System;

using Microsoft.Extensions.Configuration;

namespace Game.Server
{
    public sealed class KeepAliveSettings
    {
        private const string SectionName = "KeepAlive";
        private const string InvalidKeepAliveMessage = "The KeepAlive section of appsettings.json needs a positive PeriodSeconds and MissesToDrop.";

        public int PeriodSeconds { get; set; }

        public int MissesToDrop { get; set; }

        public TimeSpan Period => TimeSpan.FromSeconds(PeriodSeconds);

        public static KeepAliveSettings Read(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            KeepAliveSettings? settings = configuration.GetSection(SectionName).Get<KeepAliveSettings>();
            if ((settings is null) || (settings.PeriodSeconds <= 0) || (settings.MissesToDrop <= 0))
            {
                throw new InvalidOperationException(InvalidKeepAliveMessage);
            }

            return settings;
        }
    }
}

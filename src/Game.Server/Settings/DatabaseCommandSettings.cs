using System;

using Microsoft.Extensions.Configuration;

namespace Game.Server
{
    public sealed class DatabaseCommandSettings
    {
        private const string SectionName = "Database";
        private const string InvalidTimeoutMessage = "The Database section of appsettings.json needs a positive CommandTimeoutSeconds.";

        public int CommandTimeoutSeconds { get; set; }

        public static DatabaseCommandSettings Read(IConfiguration configuration)
        {
            DatabaseCommandSettings? settings = configuration.GetSection(SectionName).Get<DatabaseCommandSettings>();
            if ((settings is null) || (settings.CommandTimeoutSeconds <= 0))
            {
                throw new InvalidOperationException(InvalidTimeoutMessage);
            }

            return settings;
        }
    }
}

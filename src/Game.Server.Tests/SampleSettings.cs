using System.Collections.Generic;

using Microsoft.Extensions.Configuration;

namespace Game.Server.Tests
{
    internal static class SampleSettings
    {
        internal static IConfiguration CreateConfiguration(Dictionary<string, string?> settingValues)
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settingValues)
                .Build();

            return configuration;
        }

        internal static IConfiguration CreateEmptyConfiguration()
        {
            IConfiguration configuration = CreateConfiguration(new Dictionary<string, string?>());

            return configuration;
        }
    }
}

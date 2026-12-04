using System;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Game.Persistence
{
    public sealed class DatabaseSettings
    {
        private const string MissingConnectionMessage = "The environment variable TORRES_DB_CONNECTION is not set.";

        private readonly string _connectionString;
        private readonly int _commandTimeoutSeconds;

        private DatabaseSettings(string connectionString, int commandTimeoutSeconds)
        {
            _connectionString = connectionString;
            _commandTimeoutSeconds = commandTimeoutSeconds;
        }

        public static DatabaseSettings FromConnectionString(string? connectionString, int commandTimeoutSeconds)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(MissingConnectionMessage);
            }

            var settings = new DatabaseSettings(connectionString, commandTimeoutSeconds);

            return settings;
        }

        public void ConfigureContext(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseNpgsql(_connectionString, ConfigureNpgsql);
        }

        private void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsqlOptions)
        {
            npgsqlOptions.ExecutionStrategy(CreateExecutionStrategy);
            npgsqlOptions.CommandTimeout(_commandTimeoutSeconds);
        }

        private static IExecutionStrategy CreateExecutionStrategy(ExecutionStrategyDependencies dependencies)
        {
            var executionStrategy = new NonRetryingExecutionStrategy(dependencies);

            return executionStrategy;
        }
    }
}

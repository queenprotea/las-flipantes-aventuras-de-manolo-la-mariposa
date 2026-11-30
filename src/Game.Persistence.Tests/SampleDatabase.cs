using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using DotNet.Testcontainers.Containers;

using Microsoft.EntityFrameworkCore;

using Testcontainers.PostgreSql;

namespace Game.Persistence.Tests
{
    internal static class SampleDatabase
    {
        private const string PostgresImage = "postgres:17-alpine";
        private const string ScriptFolder = "Database";
        private const string SchemaScript = "schema.sql";
        private const string SeedScript = "seed-configuration.sql";
        private const string SearchPathOption = ";Search Path=torres";
        private const string ScriptFailedMessage = "The script {0} could not run on the test database: {1}";
        private const string NotStartedMessage = "The test database is not running yet; ResetAsync must run before the first context is created.";
        private const string ResetCommand = "TRUNCATE TABLE player, friendship, room, room_invitation, match, match_participant, match_state, password_recovery, report, sanction RESTART IDENTITY CASCADE;";

        private static readonly SemaphoreSlim _startLock = new SemaphoreSlim(1, 1);

        private static DbContextOptions<TorresDbContext>? _contextOptions;

        internal static SampleContextFactory ContextFactory { get; } = new SampleContextFactory();

        internal static async Task ResetAsync()
        {
            await EnsureStartedAsync();
            await using TorresDbContext databaseContext = ContextFactory.CreateDbContext();
            await databaseContext.Database.ExecuteSqlRawAsync(ResetCommand);
        }

        internal static DbContextOptions<TorresDbContext> ReadContextOptions()
        {
            DbContextOptions<TorresDbContext> contextOptions = _contextOptions ?? throw new InvalidOperationException(NotStartedMessage);

            return contextOptions;
        }

        private static async Task EnsureStartedAsync()
        {
            await _startLock.WaitAsync();
            try
            {
                if (_contextOptions is null)
                {
                    _contextOptions = await StartContainerAsync();
                }
            }
            finally
            {
                _startLock.Release();
            }
        }

        private static async Task<DbContextOptions<TorresDbContext>> StartContainerAsync()
        {
            PostgreSqlContainer container = new PostgreSqlBuilder(PostgresImage).Build();
            await container.StartAsync();
            await RunScriptAsync(container, SchemaScript);
            await RunScriptAsync(container, SeedScript);
            string connectionString = container.GetConnectionString() + SearchPathOption;
            DbContextOptions<TorresDbContext> contextOptions = new DbContextOptionsBuilder<TorresDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            return contextOptions;
        }

        private static async Task RunScriptAsync(PostgreSqlContainer container, string scriptName)
        {
            string scriptContent = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, ScriptFolder, scriptName));
            ExecResult scriptResult = await container.ExecScriptAsync(scriptContent);
            if (scriptResult.ExitCode != 0)
            {
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, ScriptFailedMessage, scriptName, scriptResult.Stderr));
            }
        }
    }
}

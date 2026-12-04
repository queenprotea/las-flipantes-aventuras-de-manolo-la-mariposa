using System;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class DatabaseSettingsTests
    {
        private const string ConnectionString = "Host=localhost;Port=5432;Database=torres;Username=torres_app;Password=clave";
        private const string BlankConnectionString = "   ";
        private const int CommandTimeoutSeconds = 10;

        [Fact]
        public void Test_FromConnectionString_WithoutValue_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => DatabaseSettings.FromConnectionString(null, CommandTimeoutSeconds));
        }

        [Fact]
        public void Test_FromConnectionString_WithBlankValue_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => DatabaseSettings.FromConnectionString(BlankConnectionString, CommandTimeoutSeconds));
        }

        [Fact]
        public void Test_ConfigureContext_WithConnectionString_ConfiguresTheContext()
        {
            DatabaseSettings settings = DatabaseSettings.FromConnectionString(ConnectionString, CommandTimeoutSeconds);
            var optionsBuilder = new DbContextOptionsBuilder<TorresDbContext>();

            settings.ConfigureContext(optionsBuilder);

            Assert.True(optionsBuilder.IsConfigured);
        }

        [Fact]
        public void Test_ConfigureContext_WithConnectionString_UsesNoRetries()
        {
            DatabaseSettings settings = DatabaseSettings.FromConnectionString(ConnectionString, CommandTimeoutSeconds);
            var optionsBuilder = new DbContextOptionsBuilder<TorresDbContext>();

            settings.ConfigureContext(optionsBuilder);

            using var databaseContext = new TorresDbContext(optionsBuilder.Options);
            IExecutionStrategy executionStrategy = databaseContext.Database.CreateExecutionStrategy();
            Assert.IsType<NonRetryingExecutionStrategy>(executionStrategy);
        }

        [Fact]
        public void Test_ConfigureContext_WithCommandTimeout_UsesTheCommandTimeout()
        {
            DatabaseSettings settings = DatabaseSettings.FromConnectionString(ConnectionString, CommandTimeoutSeconds);
            var optionsBuilder = new DbContextOptionsBuilder<TorresDbContext>();

            settings.ConfigureContext(optionsBuilder);

            using var databaseContext = new TorresDbContext(optionsBuilder.Options);
            int? commandTimeout = databaseContext.Database.GetCommandTimeout();
            Assert.Equal(CommandTimeoutSeconds, commandTimeout);
        }
    }
}

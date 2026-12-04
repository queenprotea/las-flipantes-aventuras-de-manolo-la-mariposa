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
        public void Test_Create_WithoutValue_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => DatabaseSettings.Create(null, CommandTimeoutSeconds));
        }

        [Fact]
        public void Test_Create_WithBlankValue_ThrowsInvalidOperationException()
        {
            Assert.Throws<InvalidOperationException>(() => DatabaseSettings.Create(BlankConnectionString, CommandTimeoutSeconds));
        }

        [Fact]
        public void Test_ConfigureContext_WithConnectionString_ConfiguresTheContext()
        {
            DatabaseSettings settings = DatabaseSettings.Create(ConnectionString, CommandTimeoutSeconds);
            var optionsBuilder = new DbContextOptionsBuilder<TorresDbContext>();

            settings.ConfigureContext(optionsBuilder);

            Assert.True(optionsBuilder.IsConfigured);
        }

        [Fact]
        public void Test_ConfigureContext_WithConnectionString_UsesNoRetries()
        {
            DatabaseSettings settings = DatabaseSettings.Create(ConnectionString, CommandTimeoutSeconds);
            var optionsBuilder = new DbContextOptionsBuilder<TorresDbContext>();

            settings.ConfigureContext(optionsBuilder);

            using var databaseContext = new TorresDbContext(optionsBuilder.Options);
            IExecutionStrategy executionStrategy = databaseContext.Database.CreateExecutionStrategy();
            Assert.IsType<NonRetryingExecutionStrategy>(executionStrategy);
        }
    }
}

using System;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Game.Persistence.Tests
{
    internal static class SampleViolations
    {
        private const string FailureMessage = "The test database rejected the row.";
        private const string Severity = "ERROR";

        internal static DbUpdateException CreateUniqueViolation(string? constraintName)
        {
            var postgresError = new PostgresException(FailureMessage, Severity, Severity, PostgresErrorCodes.UniqueViolation, constraintName: constraintName);
            var violation = new DbUpdateException(FailureMessage, postgresError);

            return violation;
        }

        internal static DbUpdateException CreateForeignKeyViolation()
        {
            var postgresError = new PostgresException(FailureMessage, Severity, Severity, PostgresErrorCodes.ForeignKeyViolation);
            var violation = new DbUpdateException(FailureMessage, postgresError);

            return violation;
        }

        internal static DbUpdateException CreateForeignKeyViolationOf(string constraintName)
        {
            var postgresError = new PostgresException(FailureMessage, Severity, Severity, PostgresErrorCodes.ForeignKeyViolation, constraintName: constraintName);
            var violation = new DbUpdateException(FailureMessage, postgresError);

            return violation;
        }

        internal static DbUpdateException CreateFailureWithoutPostgresError()
        {
            var violation = new DbUpdateException(FailureMessage, new InvalidOperationException(FailureMessage));

            return violation;
        }
    }
}

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Game.Persistence
{
    internal static class DatabaseViolation
    {
        internal static bool IsUniqueViolation(DbUpdateException exception)
        {
            bool isUniqueViolation = exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

            return isUniqueViolation;
        }

        internal static bool IsUniqueViolationOf(DbUpdateException exception, string indexName)
        {
            bool isViolationOfIndex = IsUniqueViolation(exception) && (FindViolatedConstraint(exception) == indexName);

            return isViolationOfIndex;
        }

        internal static bool IsForeignKeyViolation(DbUpdateException exception)
        {
            bool isForeignKeyViolation = exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };

            return isForeignKeyViolation;
        }

        internal static string? FindViolatedConstraint(DbUpdateException exception)
        {
            string? violatedConstraint = (exception.InnerException as PostgresException)?.ConstraintName;

            return violatedConstraint;
        }
    }
}

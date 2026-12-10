using Npgsql;

namespace Game.Services.Tests
{
    internal static class SampleDatabaseFailures
    {
        internal const string MissingTableState = "42P01";
        internal const string PermissionDeniedState = "42501";

        private const string ErrorSeverity = "ERROR";
        private const string MissingTableMessage = "relation does not exist";
        private const string PermissionDeniedMessage = "permission denied for table";

        internal static PostgresException CreateMissingTable()
        {
            var missingTable = new PostgresException(MissingTableMessage, ErrorSeverity, ErrorSeverity, MissingTableState);

            return missingTable;
        }

        internal static PostgresException CreatePermissionDenied()
        {
            var permissionDenied = new PostgresException(PermissionDeniedMessage, ErrorSeverity, ErrorSeverity, PermissionDeniedState);

            return permissionDenied;
        }
    }
}

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class DatabaseViolationTests
    {
        private const string UsernameIndex = "ux_player_username_lower";
        private const string EmailIndex = "ux_player_email_lower";

        [Fact]
        public void Test_IsUniqueViolation_OfAUniqueViolation_ReturnsTrue()
        {
            DbUpdateException exception = SampleViolations.CreateUniqueViolation(UsernameIndex);

            bool isUniqueViolation = DatabaseViolation.IsUniqueViolation(exception);

            Assert.True(isUniqueViolation);
        }

        [Fact]
        public void Test_IsUniqueViolation_OfAForeignKeyViolation_ReturnsFalse()
        {
            DbUpdateException exception = SampleViolations.CreateForeignKeyViolation();

            bool isUniqueViolation = DatabaseViolation.IsUniqueViolation(exception);

            Assert.False(isUniqueViolation);
        }

        [Fact]
        public void Test_IsUniqueViolation_WithoutPostgresError_ReturnsFalse()
        {
            DbUpdateException exception = SampleViolations.CreateFailureWithoutPostgresError();

            bool isUniqueViolation = DatabaseViolation.IsUniqueViolation(exception);

            Assert.False(isUniqueViolation);
        }

        [Fact]
        public void Test_IsUniqueViolationOf_WithTheSameIndex_ReturnsTrue()
        {
            DbUpdateException exception = SampleViolations.CreateUniqueViolation(UsernameIndex);

            bool isViolationOfIndex = DatabaseViolation.IsUniqueViolationOf(exception, UsernameIndex);

            Assert.True(isViolationOfIndex);
        }

        [Fact]
        public void Test_IsUniqueViolationOf_WithAnotherIndex_ReturnsFalse()
        {
            DbUpdateException exception = SampleViolations.CreateUniqueViolation(EmailIndex);

            bool isViolationOfIndex = DatabaseViolation.IsUniqueViolationOf(exception, UsernameIndex);

            Assert.False(isViolationOfIndex);
        }

        [Fact]
        public void Test_IsForeignKeyViolation_OfAForeignKeyViolation_ReturnsTrue()
        {
            DbUpdateException exception = SampleViolations.CreateForeignKeyViolation();

            bool isForeignKeyViolation = DatabaseViolation.IsForeignKeyViolation(exception);

            Assert.True(isForeignKeyViolation);
        }

        [Fact]
        public void Test_IsForeignKeyViolation_OfAUniqueViolation_ReturnsFalse()
        {
            DbUpdateException exception = SampleViolations.CreateUniqueViolation(UsernameIndex);

            bool isForeignKeyViolation = DatabaseViolation.IsForeignKeyViolation(exception);

            Assert.False(isForeignKeyViolation);
        }

        [Fact]
        public void Test_FindViolatedConstraint_OfAUniqueViolation_ReturnsTheIndex()
        {
            DbUpdateException exception = SampleViolations.CreateUniqueViolation(EmailIndex);

            string? violatedConstraint = DatabaseViolation.FindViolatedConstraint(exception);

            Assert.Equal(EmailIndex, violatedConstraint);
        }

        [Fact]
        public void Test_FindViolatedConstraint_WithoutPostgresError_ReturnsNull()
        {
            DbUpdateException exception = SampleViolations.CreateFailureWithoutPostgresError();

            string? violatedConstraint = DatabaseViolation.FindViolatedConstraint(exception);

            Assert.Null(violatedConstraint);
        }
    }
}

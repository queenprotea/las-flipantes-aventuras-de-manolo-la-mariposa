using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class SystemParameterRepositoryTests : IAsyncLifetime
    {
        private const string TurnSecondsCode = "turn_seconds";
        private const string SeededTurnSeconds = "90";
        private const string UnknownCode = "parametro_inexistente";

        private readonly SystemParameterRepository _parameterRepository = new SystemParameterRepository(SampleDatabase.ContextFactory);

        public Task InitializeAsync()
        {
            Task reset = SampleDatabase.ResetAsync();

            return reset;
        }

        public Task DisposeAsync()
        {
            Task disposal = Task.CompletedTask;

            return disposal;
        }

        [Fact]
        public async Task Test_FindValueAsync_OfSeededCode_ReturnsTheValue()
        {
            string? parameterValue = await _parameterRepository.FindValueAsync(TurnSecondsCode);

            Assert.Equal(SeededTurnSeconds, parameterValue);
        }

        [Fact]
        public async Task Test_FindValueAsync_OfUnknownCode_ReturnsNull()
        {
            string? parameterValue = await _parameterRepository.FindValueAsync(UnknownCode);

            Assert.Null(parameterValue);
        }
    }
}

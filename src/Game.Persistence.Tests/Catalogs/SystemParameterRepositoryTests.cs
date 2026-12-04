using System.Threading.Tasks;

using Xunit;

namespace Game.Persistence.Tests
{
    public sealed class SystemParameterRepositoryTests
    {
        private const string TurnSecondsCode = "turn_seconds";
        private const string TurnSeconds = "90";
        private const string UnknownCode = "parametro_inexistente";

        private readonly SampleContextFactory _contextFactory = new SampleContextFactory();
        private readonly SystemParameterRepository _parameterRepository;

        public SystemParameterRepositoryTests()
        {
            _parameterRepository = new SystemParameterRepository(_contextFactory);
        }

        [Fact]
        public async Task Test_FindValueAsync_OfStoredCode_ReturnsTheValue()
        {
            await _contextFactory.AddAsync(new SystemParameter { ParameterCode = TurnSecondsCode, ParameterValue = TurnSeconds });

            string? parameterValue = await _parameterRepository.FindValueAsync(TurnSecondsCode);

            Assert.Equal(TurnSeconds, parameterValue);
        }

        [Fact]
        public async Task Test_FindValueAsync_OfUnknownCode_ReturnsNull()
        {
            await _contextFactory.AddAsync(new SystemParameter { ParameterCode = TurnSecondsCode, ParameterValue = TurnSeconds });

            string? parameterValue = await _parameterRepository.FindValueAsync(UnknownCode);

            Assert.Null(parameterValue);
        }
    }
}

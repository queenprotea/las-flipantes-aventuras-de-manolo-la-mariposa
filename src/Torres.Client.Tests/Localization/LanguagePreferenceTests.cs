using Torres.Client.Localization;

using Xunit;

namespace Torres.Client.Tests
{
    public sealed class LanguagePreferenceTests
    {
        private readonly LanguagePreference _languagePreference = new LanguagePreference();

        [Fact]
        public void Test_Change_ToTheLanguageInUse_ReturnsFalse()
        {
            bool hasChanged = _languagePreference.Change(LanguagePreference.Spanish);

            Assert.False(hasChanged);
        }

        [Fact]
        public void Test_IsCurrent_OfTheLanguageInUse_ReturnsTrue()
        {
            bool isCurrentLanguage = _languagePreference.IsCurrent(LanguagePreference.Spanish);

            Assert.True(isCurrentLanguage);
        }

        [Fact]
        public void Test_IsCurrent_OfAnotherLanguage_ReturnsFalse()
        {
            bool isCurrentLanguage = _languagePreference.IsCurrent(LanguagePreference.English);

            Assert.False(isCurrentLanguage);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Game.Server.Tests
{
    public sealed class AvatarSettingsTests
    {
        private const string FolderKey = "Avatars:Folder";
        private const string UploadIdleKey = "Avatars:UploadIdleSeconds";
        private const string AvatarFolder = "avatars";
        private const string BlankFolder = "   ";
        private const string UploadIdleText = "60";
        private const string ZeroText = "0";

        private static readonly string _absoluteFolder = Path.GetTempPath();
        private static readonly string _folderInsideTheApp = Path.Combine(AppContext.BaseDirectory, AvatarFolder);

        [Fact]
        public void Test_Read_WithFolderAndIdleTime_ReturnsTheFolder()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateAvatarValues(AvatarFolder, UploadIdleText));

            AvatarSettings settings = AvatarSettings.Read(configuration);

            Assert.Equal(AvatarFolder, settings.Folder);
        }

        [Fact]
        public void Test_Read_WithBlankFolder_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateAvatarValues(BlankFolder, UploadIdleText));

            Assert.Throws<InvalidOperationException>(() => AvatarSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithZeroIdleTime_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateConfiguration(CreateAvatarValues(AvatarFolder, ZeroText));

            Assert.Throws<InvalidOperationException>(() => AvatarSettings.Read(configuration));
        }

        [Fact]
        public void Test_Read_WithoutSection_ThrowsInvalidOperationException()
        {
            IConfiguration configuration = SampleSettings.CreateEmptyConfiguration();

            Assert.Throws<InvalidOperationException>(() => AvatarSettings.Read(configuration));
        }

        [Fact]
        public void Test_ResolveFolderPath_WithRelativeFolder_StartsAtTheAppFolder()
        {
            var settings = new AvatarSettings { Folder = AvatarFolder };

            string folderPath = settings.ResolveFolderPath();

            Assert.Equal(_folderInsideTheApp, folderPath);
        }

        [Fact]
        public void Test_ResolveFolderPath_WithAbsoluteFolder_KeepsIt()
        {
            var settings = new AvatarSettings { Folder = _absoluteFolder };

            string folderPath = settings.ResolveFolderPath();

            Assert.Equal(_absoluteFolder, folderPath);
        }

        private static Dictionary<string, string?> CreateAvatarValues(string folder, string uploadIdleText)
        {
            var avatarValues = new Dictionary<string, string?>
            {
                { FolderKey, folder },
                { UploadIdleKey, uploadIdleText },
            };

            return avatarValues;
        }
    }
}

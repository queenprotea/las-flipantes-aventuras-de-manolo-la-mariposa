using Myra;

namespace Torres.Client.UI
{
    internal static class MenuLook
    {
        private static VolumeTextures? _volumeTextures;

        internal static VolumeTextures GetTextures()
        {
            _volumeTextures ??= new VolumeTextures(MyraEnvironment.GraphicsDevice);

            return _volumeTextures;
        }

        internal static void ReleaseTextures()
        {
            _volumeTextures?.Dispose();
            _volumeTextures = null;
        }
    }
}

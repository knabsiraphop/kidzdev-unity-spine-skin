using System;
using UnityEngine;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Plain built-in fallback for hand-built <see cref="RepackOptions"/> outside <see cref="SkinComposer.ApplyAsync"/>.
    /// The settings-driven default <see cref="SkinComposer.ApplyAsync"/> actually falls back to is
    /// <see cref="SpineSkinSettings.ToRepackOptions"/>, not this one.
    /// </summary>
    [Serializable]
    public struct RepackOptions
    {
        public int MaxAtlasSize;
        public int Padding;
        public TextureFormat Format;
        public bool Mipmaps;
        public bool UseOriginalNonrenderables;

        /// <summary>Release spine-unity's shared intermediate-texture cache right after this repack.</summary>
        public bool ClearCacheAfterRepack;

        public static RepackOptions Default => new RepackOptions
        {
            MaxAtlasSize = 1024,
            Padding = 2,
            Format = TextureFormat.RGBA32,
            Mipmaps = false,
            UseOriginalNonrenderables = true,
            ClearCacheAfterRepack = false
        };
    }
}

using System;
using UnityEngine;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Owns the two unmanaged-lifetime objects a repack produces - exactly what the old game code leaked by
    /// relying on a bare global <c>AtlasUtilities.ClearCache()</c> call after every build instead of scoped
    /// disposal. Composer-owned: <see cref="SkinComposer"/> disposes the previous handle itself on
    /// re-<see cref="SkinComposer.ApplyAsync"/>, so a consumer only ever has to dispose the composer, not
    /// track a handle by hand.
    /// </summary>
    public sealed class RepackedSkinHandle : IDisposable
    {
        public global::Spine.Skin RepackedSkeletonSkin { get; }
        public Texture2D Texture { get; }
        public Material Material { get; }
        public bool IsDisposed { get; private set; }

        internal RepackedSkinHandle(global::Spine.Skin repackedSkeletonSkin, Texture2D texture, Material material)
        {
            RepackedSkeletonSkin = repackedSkeletonSkin;
            Texture = texture;
            Material = material;
        }

        public void Dispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;

            if (Texture != null)
                UnityEngine.Object.Destroy(Texture);
            if (Material != null)
                UnityEngine.Object.Destroy(Material);
        }
    }
}

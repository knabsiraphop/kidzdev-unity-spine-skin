using UnityEngine;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Common atlas dimensions for a repack - a tier picker instead of a raw int avoids landing on a
    /// non-power-of-two size Spine's packer doesn't expect.
    /// </summary>
    public enum AtlasSizeTier
    {
        Small = 512,
        Medium = 1024,
        Large = 2048,
        VeryLarge = 4096
    }

    /// <summary>
    /// Project-wide defaults for <see cref="SkinComposer"/>'s repack step. Resources-loaded singleton,
    /// mirrors com.kidzdev.unity.addressables-toolkit's <c>AddressablesToolkitSettings</c>: place one
    /// instance under a Resources folder (default name <see cref="ResourcesPath"/>) and
    /// <see cref="SkinComposer.ApplyAsync"/> picks it up automatically for any repack call that doesn't pass
    /// an explicit <see cref="RepackOptions"/> override. No asset present -&gt; built-in defaults identical to
    /// the old hardcoded <see cref="RepackOptions.Default"/>, so nothing changes for existing callers until a
    /// settings asset is created.
    /// </summary>
    [CreateAssetMenu(fileName = ResourcesPath, menuName = "KidzDev/Spine Skin Settings", order = 0)]
    public sealed class SpineSkinSettings : ScriptableObject
    {
        public const string ResourcesPath = "SpineSkinSettings";

        [Header("Atlas Size")]
        [Tooltip("Bounds worst-case repack cost (CPU time to pack+encode, and the resulting texture's " +
                 "memory footprint). Pick the smallest tier your art actually needs.")]
        public AtlasSizeTier atlasSizeTier = AtlasSizeTier.Medium;

        [Header("Format")]
        public TextureFormat format = TextureFormat.RGBA32;

        [Tooltip("Off by default - repacked atlases are drawn at native size, not minified, so mip chains " +
                 "are usually wasted memory.")]
        public bool mipmaps = false;
        public int padding = 2;
        public bool useOriginalNonrenderables = true;

        [Header("Memory")]
        [Tooltip("Off (default): reuse spine-unity's internal intermediate-texture cache across repacks - " +
                 "faster when repacking several skeletons back to back (e.g. a lobby of avatars). On: " +
                 "release that cache immediately after every repack - pick this on memory-tight targets or " +
                 "when repacks are rare/one-off.")]
        public bool clearIntermediateCacheAfterRepack = false;

        [Header("Frame Pacing")]
        [Tooltip("ApplyAsync's part-combining loop already yields every few parts, but the repack bake " +
                 "itself is one unchunkable synchronous call into spine-unity. If your game ever repacks " +
                 "several skeletons in the same loading step, set this >= 1 so ApplyAsync waits that many " +
                 "extra frames between repack attempts instead of stacking several synchronous bakes into " +
                 "one frame. 0 (default) = no extra pacing - fine for a single customization screen.")]
        [Min(0)]
        public int minFramesBetweenRepacks = 0;

        public RepackOptions ToRepackOptions() => new RepackOptions
        {
            MaxAtlasSize = (int)atlasSizeTier,
            Padding = padding,
            Format = format,
            Mipmaps = mipmaps,
            UseOriginalNonrenderables = useOriginalNonrenderables,
            ClearCacheAfterRepack = clearIntermediateCacheAfterRepack
        };

        private static SpineSkinSettings instance;

        public static SpineSkinSettings Instance
        {
            get
            {
                if (instance != null)
                    return instance;

                instance = Resources.Load<SpineSkinSettings>(ResourcesPath);
                if (instance == null)
                {
                    Debug.LogWarning(
                        $"[SpineSkin] No settings asset found at 'Resources/{ResourcesPath}'. " +
                        "Using built-in repack defaults. Create one via Assets > Create > KidzDev > Spine Skin Settings.");
                    instance = CreateInstance<SpineSkinSettings>();
                }

                return instance;
            }
        }

        /// <summary>Injects a runtime-built settings instance instead of relying on Resources.Load.</summary>
        public static void OverrideInstance(SpineSkinSettings settings) => instance = settings;
    }
}

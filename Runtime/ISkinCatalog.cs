using System.Collections.Generic;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Enumerates the part skins available per category. Synchronous by design - the default
    /// (<see cref="Spine.SkeletonDataSkinCatalog"/>) reflects over already-loaded skeleton data; a
    /// consumer with a server-driven catalog resolves their own fetch and hands the result in as a
    /// <see cref="ListSkinCatalog"/>.
    /// </summary>
    public interface ISkinCatalog
    {
        IReadOnlyList<string> Categories { get; }

        /// <summary>Returns an empty list for an unknown category - never null.</summary>
        IReadOnlyList<string> GetSkins(string category);

        bool Contains(string category, string skinName);
    }
}

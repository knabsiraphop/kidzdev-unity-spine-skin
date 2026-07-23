using System;
using System.Collections.Generic;
using global::Spine;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Default <see cref="ISkinCatalog"/>: reflects over an already-loaded <see cref="SkeletonData"/>'s
    /// skins, keeping only the ones that conform to <see cref="SkinNameConvention"/> (a bare base skin like
    /// <c>"default"</c> is not part of the catalog).
    /// </summary>
    public sealed class SkeletonDataSkinCatalog : ISkinCatalog
    {
        private readonly Dictionary<string, List<string>> categoryToSkins = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly List<string> categories = new List<string>();

        public SkeletonDataSkinCatalog(SkeletonData skeletonData)
        {
            if (skeletonData == null)
                throw new ArgumentNullException(nameof(skeletonData));

            ExposedList<Skin> skins = skeletonData.Skins;
            for (int i = 0; i < skins.Count; i++)
            {
                Skin skin = skins.Items[i];
                if (!SkinNameConvention.TryParse(skin.Name, out string category, out string name))
                    continue;

                if (!categoryToSkins.TryGetValue(category, out List<string> list))
                {
                    list = new List<string>();
                    categoryToSkins[category] = list;
                    categories.Add(category);
                }

                list.Add(name);
            }
        }

        public IReadOnlyList<string> Categories => categories;

        public IReadOnlyList<string> GetSkins(string category) =>
            categoryToSkins.TryGetValue(category, out List<string> skins) ? skins : Array.Empty<string>();

        public bool Contains(string category, string skinName) =>
            categoryToSkins.TryGetValue(category, out List<string> skins) && skins.Contains(skinName);
    }
}

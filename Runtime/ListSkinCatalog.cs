using System;
using System.Collections.Generic;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// Plain in-memory <see cref="ISkinCatalog"/> built from a flat list of full skin names (e.g.
    /// <c>"hair/blonde"</c>). Entries that don't conform to <see cref="SkinNameConvention"/> are skipped.
    /// Useful standalone - e.g. built from a server response - with no Spine dependency at all.
    /// </summary>
    public sealed class ListSkinCatalog : ISkinCatalog
    {
        private readonly Dictionary<string, List<string>> categoryToSkins = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly List<string> categories = new List<string>();

        public ListSkinCatalog(IEnumerable<string> skinNames)
        {
            if (skinNames == null)
                throw new ArgumentNullException(nameof(skinNames));

            foreach (string skinName in skinNames)
            {
                if (!SkinNameConvention.TryParse(skinName, out string category, out string name))
                    continue;

                if (!categoryToSkins.TryGetValue(category, out List<string> skins))
                {
                    skins = new List<string>();
                    categoryToSkins[category] = skins;
                    categories.Add(category);
                }

                if (!skins.Contains(name))
                    skins.Add(name);
            }
        }

        public IReadOnlyList<string> Categories => categories;

        public IReadOnlyList<string> GetSkins(string category) =>
            categoryToSkins.TryGetValue(category, out List<string> skins) ? skins : Array.Empty<string>();

        public bool Contains(string category, string skinName) =>
            categoryToSkins.TryGetValue(category, out List<string> skins) && skins.Contains(skinName);
    }
}

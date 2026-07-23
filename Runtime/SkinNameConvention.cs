using System;

namespace KidzDev.Unity.SpineSkin
{
    /// <summary>
    /// The "category/name" naming convention a Spine skin must follow to be recognized as a composable
    /// part (e.g. a skin literally named <c>hair/blonde</c>). Skins that don't conform (a bare
    /// <c>"default"</c> base skin, or anything without a separator) are simply not part of the catalog.
    /// </summary>
    public static class SkinNameConvention
    {
        public const char Separator = '/';

        /// <summary>
        /// Splits on the first <see cref="Separator"/> only, so a name like <c>"hair/long/blonde"</c>
        /// yields category <c>"hair"</c>, name <c>"long/blonde"</c>. Rejects names with no separator,
        /// a leading separator (empty category), or a trailing separator (empty name).
        /// </summary>
        public static bool TryParse(string skinName, out string category, out string name)
        {
            category = null;
            name = null;

            if (string.IsNullOrEmpty(skinName))
                return false;

            int index = skinName.IndexOf(Separator);
            if (index <= 0 || index == skinName.Length - 1)
                return false;

            category = skinName.Substring(0, index);
            name = skinName.Substring(index + 1);
            return true;
        }

        public static string Compose(string category, string name)
        {
            if (string.IsNullOrEmpty(category))
                throw new ArgumentException("category must not be null or empty", nameof(category));
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("name must not be null or empty", nameof(name));

            return category + Separator + name;
        }
    }
}

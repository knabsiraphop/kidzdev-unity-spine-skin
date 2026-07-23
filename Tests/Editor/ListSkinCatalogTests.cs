using System.Collections.Generic;
using KidzDev.Unity.SpineSkin;
using NUnit.Framework;

namespace KidzDev.Unity.SpineSkin.Tests.Editor
{
    public class ListSkinCatalogTests
    {
        [Test]
        public void Categories_ReflectsConformingEntriesOnly()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde", "hair/black", "outfit/casual", "default", "no-slash" });

            CollectionAssert.AreEquivalent(new[] { "hair", "outfit" }, catalog.Categories);
        }

        [Test]
        public void GetSkins_ReturnsSkinsForCategory()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde", "hair/black", "outfit/casual" });

            CollectionAssert.AreEquivalent(new[] { "blonde", "black" }, catalog.GetSkins("hair"));
        }

        [Test]
        public void GetSkins_UnknownCategory_ReturnsEmptyNotNull()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde" });

            IReadOnlyList<string> skins = catalog.GetSkins("outfit");

            Assert.IsNotNull(skins);
            Assert.IsEmpty(skins);
        }

        [Test]
        public void Contains_IsOrdinalCaseSensitive()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde" });

            Assert.IsTrue(catalog.Contains("hair", "blonde"));
            Assert.IsFalse(catalog.Contains("hair", "Blonde"));
            Assert.IsFalse(catalog.Contains("Hair", "blonde"));
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using KidzDev.Unity.SpineSkin;
using NUnit.Framework;
using UnityEngine;

namespace KidzDev.Unity.SpineSkin.Tests.Editor
{
    public class SkinLoadoutTests
    {
        [Test]
        public void Set_ThenTryGet_ReturnsSkinName()
        {
            var loadout = new SkinLoadout();

            loadout.Set("hair", "blonde");

            Assert.IsTrue(loadout.TryGet("hair", out string skinName));
            Assert.AreEqual("blonde", skinName);
        }

        [Test]
        public void Set_Overwrite_ReplacesPreviousValue()
        {
            var loadout = new SkinLoadout();

            loadout.Set("hair", "blonde");
            loadout.Set("hair", "black");

            Assert.IsTrue(loadout.TryGet("hair", out string skinName));
            Assert.AreEqual("black", skinName);
        }

        [Test]
        public void Set_EmptySkinName_ClearsCategory()
        {
            var loadout = new SkinLoadout();
            loadout.Set("hair", "blonde");

            loadout.Set("hair", "");

            Assert.IsFalse(loadout.TryGet("hair", out _));
        }

        [Test]
        public void Clear_RemovesCategory()
        {
            var loadout = new SkinLoadout();
            loadout.Set("hair", "blonde");

            loadout.Clear("hair");

            Assert.IsFalse(loadout.TryGet("hair", out _));
        }

        [Test]
        public void TryGet_EmptyLoadout_ReturnsFalse()
        {
            var loadout = new SkinLoadout();

            Assert.IsFalse(loadout.TryGet("hair", out string skinName));
            Assert.IsNull(skinName);
        }

        [Test]
        public void SerializationRoundTrip_PreservesEntries()
        {
            var loadout = new SkinLoadout();
            loadout.Set("hair", "blonde");
            loadout.Set("outfit", "casual");

            string json = JsonUtility.ToJson(loadout);
            var restored = JsonUtility.FromJson<SkinLoadout>(json);

            Assert.IsTrue(restored.TryGet("hair", out string hair));
            Assert.AreEqual("blonde", hair);
            Assert.IsTrue(restored.TryGet("outfit", out string outfit));
            Assert.AreEqual("casual", outfit);
        }

        [Test]
        public void SerializationRoundTrip_EmptyLoadout_StaysEmpty()
        {
            var loadout = new SkinLoadout();

            string json = JsonUtility.ToJson(loadout);
            var restored = JsonUtility.FromJson<SkinLoadout>(json);

            Assert.IsEmpty(restored.Categories);
        }

        [Test]
        public void Entries_ExposesAllSetCategories()
        {
            var loadout = new SkinLoadout();
            loadout.Set("hair", "blonde");
            loadout.Set("outfit", "casual");

            List<(string Category, string SkinName)> entries = loadout.Entries.ToList();

            Assert.AreEqual(2, entries.Count);
            CollectionAssert.AreEquivalent(new[] { "hair", "outfit" }, entries.Select(e => e.Category));
        }
    }
}

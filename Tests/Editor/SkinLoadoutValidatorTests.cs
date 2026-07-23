using KidzDev.Unity.SpineSkin;
using NUnit.Framework;

namespace KidzDev.Unity.SpineSkin.Tests.Editor
{
    public class SkinLoadoutValidatorTests
    {
        [Test]
        public void Validate_AllEntriesKnown_IsValid()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde", "outfit/casual" });
            var loadout = new SkinLoadout();
            loadout.Set("hair", "blonde");
            loadout.Set("outfit", "casual");

            SkinLoadoutValidationResult result = SkinLoadoutValidator.Validate(loadout, catalog);

            Assert.IsTrue(result.IsValid);
            Assert.IsEmpty(result.Issues);
        }

        [Test]
        public void Validate_UnknownCategory_ReportsIssue()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde" });
            var loadout = new SkinLoadout();
            loadout.Set("weapon", "sword");

            SkinLoadoutValidationResult result = SkinLoadoutValidator.Validate(loadout, catalog);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(SkinLoadoutIssueKind.UnknownCategory, result.Issues[0].Kind);
            Assert.AreEqual("weapon", result.Issues[0].Category);
        }

        [Test]
        public void Validate_UnknownSkinInKnownCategory_ReportsIssue()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde" });
            var loadout = new SkinLoadout();
            loadout.Set("hair", "removed-skin");

            SkinLoadoutValidationResult result = SkinLoadoutValidator.Validate(loadout, catalog);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(SkinLoadoutIssueKind.UnknownSkin, result.Issues[0].Kind);
            Assert.AreEqual("hair", result.Issues[0].Category);
            Assert.AreEqual("removed-skin", result.Issues[0].SkinName);
        }

        [Test]
        public void Validate_EmptyLoadout_IsValid()
        {
            var catalog = new ListSkinCatalog(new[] { "hair/blonde" });
            var loadout = new SkinLoadout();

            SkinLoadoutValidationResult result = SkinLoadoutValidator.Validate(loadout, catalog);

            Assert.IsTrue(result.IsValid);
        }
    }
}

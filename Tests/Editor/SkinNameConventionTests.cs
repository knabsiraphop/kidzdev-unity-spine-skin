using KidzDev.Unity.SpineSkin;
using NUnit.Framework;

namespace KidzDev.Unity.SpineSkin.Tests.Editor
{
    public class SkinNameConventionTests
    {
        [Test]
        public void TryParse_SimpleCategorySlashName_Splits()
        {
            bool ok = SkinNameConvention.TryParse("hair/blonde", out string category, out string name);

            Assert.IsTrue(ok);
            Assert.AreEqual("hair", category);
            Assert.AreEqual("blonde", name);
        }

        [Test]
        public void TryParse_MultipleSlashes_SplitsOnFirstOnly()
        {
            bool ok = SkinNameConvention.TryParse("hair/long/blonde", out string category, out string name);

            Assert.IsTrue(ok);
            Assert.AreEqual("hair", category);
            Assert.AreEqual("long/blonde", name);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("default")]
        [TestCase("/blonde")]
        [TestCase("hair/")]
        [TestCase("   ")]
        public void TryParse_NonConformingNames_Rejected(string skinName)
        {
            bool ok = SkinNameConvention.TryParse(skinName, out string category, out string name);

            Assert.IsFalse(ok);
            Assert.IsNull(category);
            Assert.IsNull(name);
        }

        [Test]
        public void Compose_RoundTripsWithTryParse()
        {
            string composed = SkinNameConvention.Compose("hair", "blonde");

            Assert.AreEqual("hair/blonde", composed);
            Assert.IsTrue(SkinNameConvention.TryParse(composed, out string category, out string name));
            Assert.AreEqual("hair", category);
            Assert.AreEqual("blonde", name);
        }
    }
}

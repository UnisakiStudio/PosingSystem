using NUnit.Framework;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public sealed class PosingSystemToolWarningTests : SharedLanguagePreferenceTestBase
    {
        [TestCase("1.1559.0", true)]
        [TestCase("1.1560.0", true)]
        [TestCase("1.1561.0", true)]
        [TestCase("1.1558.0", false)]
        [TestCase("1.1562.0", false)]
        [TestCase("1.1564.0", false)]
        [TestCase("1.1561.0-beta.1", false)]
        [TestCase("1.1561.01", false)]
        [TestCase("1.1561", false)]
        [TestCase("1.15610.0", false)]
        [TestCase("1.1561.0-dev", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void OnlyConfirmedReleasesMatch(string version, bool expected)
        {
            Assert.AreEqual(expected, PosingSystemToolWarning.Affected(version));
        }

        [Test]
        public void WarningFollowsLanguageChangesAndKeepsBothVersions()
        {
            PosingSystemLocalization.Select("ja");
            var source = PosingSystemToolWarning.Message("1.1561.0");
            var title = PosingSystemToolWarning.Title;
            var proceed = PosingSystemToolWarning.ContinueLabel;
            foreach (var language in PosingSystemLocalization.Codes)
            {
                if (language == "ja") continue;
                PosingSystemLocalization.Select(language);
                var message = PosingSystemToolWarning.Message("1.1561.0");
                Assert.AreNotEqual(source, message, language);
                Assert.AreNotEqual(title, PosingSystemToolWarning.Title, language);
                Assert.AreNotEqual(proceed, PosingSystemToolWarning.ContinueLabel, language);
                Assert.AreNotEqual("キャンセル", PosingSystemLocalization.Text("キャンセル"), language);
                foreach (var term in new[] { "1.1561.0", "1.1562.0", "VRCFury", "Avatar Optimizer", "ALCOM", "VCC" })
                    StringAssert.Contains(term, message, language);
            }
            PosingSystemLocalization.Select("ja");
            Assert.AreEqual(source, PosingSystemToolWarning.Message("1.1561.0"));
            Assert.AreEqual(title, PosingSystemToolWarning.Title);
            Assert.AreEqual(proceed, PosingSystemToolWarning.ContinueLabel);
        }
    }
}
